#!/usr/bin/env bash
# Exercises the full nomination lifecycle via API calls and validates state transitions.
# Usage: ./scripts/verify-saga-flow.sh [BASE_URL]
# BASE_URL defaults to http://localhost:8080
set -euo pipefail

BASE=${1:-http://localhost:8080}
PASS=0
FAIL=0

green() { printf "\033[32m%s\033[0m\n" "$1"; }
red()   { printf "\033[31m%s\033[0m\n" "$1"; }
bold()  { printf "\033[1m%s\033[0m\n" "$1"; }

check() {
    local label=$1 actual=$2 expected=$3
    if [ "$actual" = "$expected" ]; then
        green "  PASS: $label = $actual"
        PASS=$((PASS + 1))
    else
        red "  FAIL: $label = $actual (expected $expected)"
        FAIL=$((FAIL + 1))
    fi
}

# Helper: poll until nomination reaches expected status (timeout after 20s)
wait_for_nomination_status() {
    local nom_id=$1 expected=$2 timeout=20
    for i in $(seq 1 "$timeout"); do
        local status
        status=$(curl -sf "$BASE/api/nominations/$nom_id" | jq -r '.status')
        if [ "$status" = "$expected" ]; then
            check "Nomination status" "$status" "$expected"
            return 0
        fi
        sleep 1
    done
    check "Nomination status (TIMEOUT)" "$status" "$expected"
    return 1
}

bold "=== MidstreamHub Saga Flow Verification ==="
echo "Base URL: $BASE"
echo ""

# -----------------------------------------------------------
bold "Step 1: Get an active contract"
CONTRACT=$(curl -sf "$BASE/api/contracts?status=Active" | jq -r '.[0]')
CONTRACT_ID=$(echo "$CONTRACT" | jq -r '.id')
PRODUCT=$(echo "$CONTRACT" | jq -r '.productCode')
UOM=$(echo "$CONTRACT" | jq -r '.unitOfMeasure')
echo "  Contract: $CONTRACT_ID (product=$PRODUCT, uom=$UOM)"

if [ "$CONTRACT_ID" = "null" ] || [ -z "$CONTRACT_ID" ]; then
    red "  No active contracts found. Seed data may be missing."
    exit 1
fi

# -----------------------------------------------------------
bold "Step 2: Create nomination -> expect Submitted"
NOM_ID=$(curl -sf -X POST "$BASE/api/nominations" \
    -H 'Content-Type: application/json' \
    -d "{
        \"contractId\":\"$CONTRACT_ID\",
        \"productCode\":\"$PRODUCT\",
        \"nominatedVolume\":5000,
        \"unitOfMeasure\":\"$UOM\",
        \"scheduledDeliveryDate\":\"$(date -u +%Y-%m-%dT%H:%M:%SZ)\"
    }" | jq -r '.id')
echo "  Created nomination: $NOM_ID"

NOM_STATUS=$(curl -sf "$BASE/api/nominations/$NOM_ID" | jq -r '.status')
check "Nomination initial status" "$NOM_STATUS" "Submitted"

# -----------------------------------------------------------
bold "Step 3: Wait for saga -> expect Scheduled (movement auto-created)"
wait_for_nomination_status "$NOM_ID" "Scheduled"

# -----------------------------------------------------------
bold "Step 4: Verify linked movement exists"
MVT_ID=$(curl -sf "$BASE/api/movements?nominationId=$NOM_ID" | jq -r '.[0].id')
echo "  Movement: $MVT_ID"

if [ "$MVT_ID" = "null" ] || [ -z "$MVT_ID" ]; then
    red "  No movement found for nomination $NOM_ID"
    FAIL=$((FAIL + 1))
else
    MVT_STATUS=$(curl -sf "$BASE/api/movements/$MVT_ID" | jq -r '.status')
    check "Movement status after scheduling" "$MVT_STATUS" "Scheduled"
fi

# -----------------------------------------------------------
bold "Step 5: Begin Transit -> expect movement InTransit, nomination InProgress"
curl -sf -X PUT "$BASE/api/movements/$MVT_ID/begin-transit" > /dev/null
echo "  -> Called begin-transit"

sleep 1
MVT_STATUS=$(curl -sf "$BASE/api/movements/$MVT_ID" | jq -r '.status')
check "Movement status after begin-transit" "$MVT_STATUS" "InTransit"

wait_for_nomination_status "$NOM_ID" "InProgress"

# -----------------------------------------------------------
bold "Step 6: Verify InProgress filter works"
IN_PROGRESS=$(curl -sf "$BASE/api/nominations?status=InProgress" | jq 'length')
if [ "$IN_PROGRESS" -ge 1 ]; then
    green "  PASS: GET /api/nominations?status=InProgress returned $IN_PROGRESS result(s)"
    PASS=$((PASS + 1))
else
    red "  FAIL: GET /api/nominations?status=InProgress returned 0 results"
    FAIL=$((FAIL + 1))
fi

# -----------------------------------------------------------
bold "Step 7: Deliver -> expect movement Delivered, nomination still InProgress"
curl -sf -X PUT "$BASE/api/movements/$MVT_ID/deliver" > /dev/null
echo "  -> Called deliver"

sleep 1
MVT_STATUS=$(curl -sf "$BASE/api/movements/$MVT_ID" | jq -r '.status')
check "Movement status after deliver" "$MVT_STATUS" "Delivered"

NOM_STATUS=$(curl -sf "$BASE/api/nominations/$NOM_ID" | jq -r '.status')
check "Nomination status unchanged after deliver" "$NOM_STATUS" "InProgress"

# -----------------------------------------------------------
bold "Step 8: Confirm Movement -> expect Confirmed, then nomination Completed"
curl -sf -X PUT "$BASE/api/movements/$MVT_ID/confirm" \
    -H 'Content-Type: application/json' \
    -d "{
        \"movementId\":\"$MVT_ID\",
        \"actualVolume\":4900,
        \"measurementGravity\":59.5,
        \"measurementTemperature\":72.0
    }" > /dev/null
echo "  -> Called confirm (actualVolume=4900)"

sleep 1
MVT_STATUS=$(curl -sf "$BASE/api/movements/$MVT_ID" | jq -r '.status')
check "Movement status after confirm" "$MVT_STATUS" "Confirmed"

wait_for_nomination_status "$NOM_ID" "Completed"

# -----------------------------------------------------------
bold "Step 9: Verify accounting balance period was created"
sleep 2
BP_COUNT=$(curl -sf "$BASE/api/accounting/balance-periods" | jq 'length')
if [ "$BP_COUNT" -ge 1 ]; then
    green "  PASS: Balance periods count = $BP_COUNT"
    PASS=$((PASS + 1))
else
    red "  FAIL: Balance periods count = $BP_COUNT (expected >= 1)"
    FAIL=$((FAIL + 1))
fi

# -----------------------------------------------------------
bold "Step 10: Test rejection path"
NOM2_ID=$(curl -sf -X POST "$BASE/api/nominations" \
    -H 'Content-Type: application/json' \
    -d "{
        \"contractId\":\"$CONTRACT_ID\",
        \"productCode\":\"$PRODUCT\",
        \"nominatedVolume\":3000,
        \"unitOfMeasure\":\"$UOM\",
        \"scheduledDeliveryDate\":\"$(date -u +%Y-%m-%dT%H:%M:%SZ)\"
    }" | jq -r '.id')
echo "  Created nomination for rejection: $NOM2_ID"

wait_for_nomination_status "$NOM2_ID" "Scheduled"

curl -sf -X PUT "$BASE/api/nominations/$NOM2_ID/reject" \
    -H 'Content-Type: application/json' \
    -d '{"reason":"Demo rejection test"}' > /dev/null

NOM2_STATUS=$(curl -sf "$BASE/api/nominations/$NOM2_ID" | jq -r '.status')
check "Rejected nomination status" "$NOM2_STATUS" "Rejected"

# -----------------------------------------------------------
echo ""
bold "=== Results ==="
green "  Passed: $PASS"
if [ "$FAIL" -gt 0 ]; then
    red "  Failed: $FAIL"
    exit 1
else
    green "  Failed: 0"
    bold "  All checks passed!"
fi
