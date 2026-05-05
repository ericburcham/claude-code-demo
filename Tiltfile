# MidstreamHub — Tilt Local Development Orchestration
# Usage: tilt up

# ============================================================================
# Configuration
# ============================================================================

# Services that have been implemented (add to this list as services are built)
ACTIVE_SERVICES = ["contracts", "nominations", "movements", "accounting"]

# Service port mappings
SERVICE_PORTS = {
    "contracts": 5001,
    "nominations": 5002,
    "movements": 5003,
    "accounting": 5004,
}

# Pascal-case names for .NET project paths
SERVICE_NAMES = {
    "contracts": "Contracts",
    "nominations": "Nominations",
    "movements": "Movements",
    "accounting": "Accounting",
}

# ============================================================================
# Infrastructure
# ============================================================================

# Apply namespace first, then all infrastructure manifests
k8s_yaml("k8s/infrastructure/namespace.yaml")
k8s_yaml("k8s/infrastructure/sqlserver.yaml")
k8s_yaml("k8s/infrastructure/rabbitmq.yaml")
k8s_yaml("k8s/infrastructure/configmap.yaml")
k8s_yaml("k8s/infrastructure/nginx-ingress.yaml")

# SQL Server
k8s_resource(
    "sqlserver",
    port_forwards=["1433:1433"],
    labels=["infrastructure"],
)

# RabbitMQ
k8s_resource(
    "rabbitmq",
    port_forwards=["5672:5672", "15672:15672"],
    labels=["infrastructure"],
)

# Nginx reverse proxy (unified API gateway)
k8s_resource(
    "nginx-ingress",
    port_forwards=["8080:8080"],
    resource_deps=["contracts-api", "nominations-api", "movements-api", "accounting-api"],
    labels=["infrastructure"],
)

# ============================================================================
# Migration Jobs
# ============================================================================

for svc in ACTIVE_SERVICES:
    name = SERVICE_NAMES[svc]

    docker_build(
        "midstreamhub/%s-migrations" % svc,
        context=".",
        dockerfile="Dockerfile.migrations",
        build_args={"SERVICE_NAME": name},
        only=[
            "docker/certs",
            "src/MidstreamHub.sln",
            "src/Directory.Build.props",
            "src/Directory.Packages.props",
            "src/StyleCopAnalyzers.ruleset",
            "src/stylecop.json",
            "src/nuget.config",
            "local-nuget",
            "src/Shared",
            "src/%s/MidstreamHub.%s.Migrations" % (name, name),
            "src/%s/MidstreamHub.%s.Migrations.Runner" % (name, name),
        ],
    )

    k8s_yaml("k8s/migrations/%s-migrations.yaml" % svc)

    k8s_resource(
        "%s-migrations" % svc,
        resource_deps=["sqlserver"],
        labels=["migrations"],
    )

# NServiceBus persistence migrations (cross-cutting, no API service)
docker_build(
    "midstreamhub/nservicebus-migrations",
    context=".",
    dockerfile="Dockerfile.migrations",
    build_args={"SERVICE_NAME": "NServiceBus"},
    only=[
        "docker/certs",
        "src/MidstreamHub.sln",
        "src/Directory.Build.props",
        "src/Directory.Packages.props",
        "src/StyleCopAnalyzers.ruleset",
        "src/stylecop.json",
        "src/nuget.config",
        "local-nuget",
        "src/Shared",
        "src/NServiceBus/MidstreamHub.NServiceBus.Migrations",
        "src/NServiceBus/MidstreamHub.NServiceBus.Migrations.Runner",
    ],
)
k8s_yaml("k8s/migrations/nservicebus-migrations.yaml")
k8s_resource(
    "nservicebus-migrations",
    resource_deps=["sqlserver"],
    labels=["migrations"],
)

# ============================================================================
# .NET API Services
# ============================================================================

for svc in ACTIVE_SERVICES:
    name = SERVICE_NAMES[svc]
    port = SERVICE_PORTS[svc]

    docker_build(
        "midstreamhub/%s-api" % svc,
        context=".",
        dockerfile="Dockerfile.api",
        build_args={"SERVICE_NAME": name},
        only=[
            "docker/certs",
            "src/MidstreamHub.sln",
            "src/Directory.Build.props",
            "src/Directory.Packages.props",
            "src/StyleCopAnalyzers.ruleset",
            "src/stylecop.json",
            "src/nuget.config",
            "local-nuget",
            "src/Shared",
            "src/%s" % name,
        ],
        live_update=[
            fall_back_on(["src/Directory.Build.props", "src/Directory.Packages.props"]),
            sync("src/Shared", "/src/Shared"),
            sync("src/%s" % name, "/src/%s" % name),
        ],
    )

    k8s_yaml("k8s/services/%s-api.yaml" % svc)

    k8s_resource(
        "%s-api" % svc,
        port_forwards=["%d:8080" % port],
        resource_deps=["%s-migrations" % svc, "nservicebus-migrations", "rabbitmq"],
        labels=["services"],
    )

# ============================================================================
# Nominations Saga Worker
# ============================================================================

docker_build(
    "midstreamhub/nominations-saga",
    context=".",
    dockerfile="docker/Dockerfile.nominations-saga",
    only=[
        "docker/certs",
        "src/MidstreamHub.sln",
        "src/Directory.Build.props",
        "src/Directory.Packages.props",
        "src/StyleCopAnalyzers.ruleset",
        "src/stylecop.json",
        "src/nuget.config",
        "local-nuget",
        "src/Shared",
        "src/Nominations/MidstreamHub.Nominations.Saga",
    ],
)

k8s_yaml("k8s/services/nominations-saga.yaml")

k8s_resource(
    "nominations-saga",
    resource_deps=["nservicebus-migrations", "nominations-migrations", "rabbitmq"],
    labels=["services"],
)

# ============================================================================
# React Frontend
# ============================================================================

docker_build(
    "midstreamhub/web-ui",
    context=".",
    dockerfile="Dockerfile.web",
    target="dev",
    only=[
        "src/Web/midstreamhub-ui",
        "docker/certs",
    ],
    live_update=[
        fall_back_on(["src/Web/midstreamhub-ui/package.json", "src/Web/midstreamhub-ui/package-lock.json"]),
        sync("src/Web/midstreamhub-ui/src", "/app/src"),
        sync("src/Web/midstreamhub-ui/public", "/app/public"),
        sync("src/Web/midstreamhub-ui/index.html", "/app/index.html"),
    ],
)

k8s_yaml("k8s/services/web-ui.yaml")

k8s_resource(
    "web-ui",
    port_forwards=["3000:3000"],
    resource_deps=["nginx-ingress"],
    labels=["frontend"],
)

# ============================================================================
# Tilt Buttons
# ============================================================================

# Button: Rebuild Nuke build
local_resource(
    "nuke-build",
    cmd="cd build && dotnet run -- compile",
    auto_init=False,
    trigger_mode=TRIGGER_MODE_MANUAL,
    labels=["tools"],
)

# Button: Re-run all migrations
local_resource(
    "rerun-migrations",
    cmd=" && ".join(
        ["kubectl delete job nservicebus-migrations -n midstreamhub --ignore-not-found && kubectl apply -f k8s/migrations/nservicebus-migrations.yaml"] +
        [
            "kubectl delete job %s-migrations -n midstreamhub --ignore-not-found" % svc +
            " && kubectl apply -f k8s/migrations/%s-migrations.yaml" % svc
            for svc in ACTIVE_SERVICES
        ]
    ),
    auto_init=False,
    trigger_mode=TRIGGER_MODE_MANUAL,
    resource_deps=["sqlserver"],
    labels=["tools"],
)

# ============================================================================
# Placeholder services (uncomment when implemented)
# ============================================================================

# To enable a new service, add it to ACTIVE_SERVICES at the top of this file.
# Ensure the following exist:
#   - k8s/services/{name}-api.yaml
#   - k8s/migrations/{name}-migrations.yaml
#   - src/{Name}/MidstreamHub.{Name}.Api/*.csproj
#   - src/{Name}/MidstreamHub.{Name}.Migrations.Runner/*.csproj
