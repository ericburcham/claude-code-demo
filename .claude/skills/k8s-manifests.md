# Kubernetes Manifests Skill

## Namespace

All MidstreamHub resources live in the `midstreamhub` namespace.

## Service Deployment Template

Each API service deployment follows this pattern:

```yaml
apiVersion: apps/v1
kind: Deployment
metadata:
  name: {service-name}-api
  namespace: midstreamhub
spec:
  replicas: 1
  selector:
    matchLabels:
      app: {service-name}-api
  template:
    metadata:
      labels:
        app: {service-name}-api
    spec:
      containers:
        - name: {service-name}-api
          image: midstreamhub-{service-name}-api
          ports:
            - containerPort: {port}
          envFrom:
            - configMapRef:
                name: midstreamhub-config
            - secretRef:
                name: midstreamhub-secrets
```

## Service Exposure

```yaml
apiVersion: v1
kind: Service
metadata:
  name: {service-name}-api
  namespace: midstreamhub
spec:
  selector:
    app: {service-name}-api
  ports:
    - port: {port}
      targetPort: {port}
```

## Migration Job Template

Migration runners are K8S Jobs, not Deployments:

```yaml
apiVersion: batch/v1
kind: Job
metadata:
  name: {service-name}-migration
  namespace: midstreamhub
spec:
  backoffLimit: 3
  template:
    spec:
      restartPolicy: Never
      containers:
        - name: migration
          image: midstreamhub-{service-name}-migrations
          envFrom:
            - configMapRef:
                name: midstreamhub-config
            - secretRef:
                name: midstreamhub-secrets
```

## Nginx Reverse Proxy Routing

The nginx-ingress is a plain nginx:alpine reverse proxy (NOT a K8S Ingress Controller).
Each service gets an `upstream` block and a `location` block in the nginx ConfigMap:

```nginx
upstream {service}_api {
    server {service-name}-api:{port};
}

location /api/{service-name} {
    proxy_pass http://{service}_api/api/{service-name};
    proxy_set_header Host $host;
    proxy_set_header X-Real-IP $remote_addr;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    add_header Cache-Control "no-cache, no-store, must-revalidate" always;
    add_header Pragma "no-cache" always;
}
```

**CRITICAL**: NO trailing slashes on `location` or `proxy_pass` — nginx auto-redirects
trailing-slash locations with 301s that expose internal K8S hostnames.

## Port Assignments

| Service | Port |
|---------|------|
| Contracts API | 5001 |
| Nominations API | 5002 |
| Movements API | 5003 |
| Accounting API | 5004 |
| Web UI | 3000 |

## ConfigMap and Secrets

- Shared ConfigMap `midstreamhub-config`: host/port for SQL Server and RabbitMQ
- Shared Secret `midstreamhub-secrets`: SA password and other credentials
- Connection strings assembled from ConfigMap values in each service's environment
