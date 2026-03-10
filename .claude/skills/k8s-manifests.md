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

## Ingress Routing

Each service gets a route in the nginx ingress:

```yaml
- path: /api/{service-name}(/|$)(.*)
  pathType: ImplementationSpecific
  backend:
    service:
      name: {service-name}-api
      port:
        number: {port}
```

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
