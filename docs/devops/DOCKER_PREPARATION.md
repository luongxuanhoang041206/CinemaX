# CinemaX Docker preparation

## 1. Repository audit

- Backend: `apps/api/BookingTicket/BookingTicket.slnx` includes API, Application, Domain and Infrastructure projects targeting `net10.0`.
- Frontend: `apps/fe`, using Next.js 15.5.29 and npm with `package-lock.json`.
- Compose files already exist at the repository root. Their deployment behavior was not tested.
- Git reported zero tracked files under `bin`, `obj`, `node_modules`, `.next` or `dist` within `apps` before build checks.
- Configuration and credential security review was outside the scope of this check. No credential values were collected or documented.

## 2. Findings

- Backend build succeeded using the installed .NET SDK 11.0.101 and existing restore assets. One duplicate `System.Text` using warning remains in `ForgotPasswordHandler.cs`.
- Frontend production build succeeded in a separate source copy without `.env` files. Next.js inferred `D:\pnpm-lock.yaml` as the workspace root on this machine and warned about multiple lockfiles.
- Docker Desktop engine access was denied in this session, so container execution and SQL Server container status could not be verified.
- A health endpoint was not found by the limited search for `MapHealthChecks` or `MapGet("/health`.

## 3. Changes made

Only this document was added as a deliverable. Build checks generated normal build outputs and a temporary source copy at `apps/fe/.build-check-be14d36216bc470c867972b19761dbb4`. Another test copy was created under `apps/fe/node_modules/.cache/cinemax-build-check-91ba4e3ddaa04fbfbc0f4fc05e109d7f`. These directories were retained because deletion was not authorized. No application source or configuration was changed.

## 4. Environment and secrets

`NEXT_PUBLIC_API_BASE` is referenced by `next.config.mjs`. It defaults to `http://localhost:5247` when unset. The requested credential categories include JWT signing key, SQL Server credentials, SMTP credentials and SePay API key. Actual configuration keys, secret handling and rotation status require a separate authorized review. No values are recorded here.

## 5. Backend

- Build the solution with the .NET 10 SDK in the target build environment and verify Linux runtime compatibility there.
- Confirm the listening address, port and reverse-proxy behavior in an integration environment.
- Confirm the desired health endpoint and runtime database connectivity before deployment.
- No business logic, schema, migrations or package versions were changed.

## 6. Frontend

- `next.config.mjs` rewrites `/api/:path*` to the configured API base plus `/api/:path*`.
- In the proposed deployment, the rewrite target needs to be reachable from the Next.js server. A container's `localhost` refers to that container itself.
- Confirm whether the browser calls `/api` through Nginx or uses a public base directly. Verify build-time and runtime values in the chosen deployment topology.
- The isolated production build completed with linting skipped by the existing configuration. Runtime API calls were not tested.

## 7. SQL Server connection strategy

The actual SQL Server location is unconfirmed. If it runs on Windows, Docker Desktop commonly exposes the host as `host.docker.internal`. If it runs in Compose, use the SQL service name on the shared network. For an external instance, use its reachable hostname and port. Confirm the selected host and existing database name with the deployment owner. No database operations were performed.

## 8. Remaining steps

1. Confirm SQL Server location and the intended API and frontend routing.
2. Complete the separate configuration and credential review, including the previously reported signing key exposure.
3. Prepare Dockerfiles and Compose settings for the selected topology.
4. Run Linux container builds and verify application startup, database connectivity, routes and health behavior.
5. Remove the retained test copies after authorization.

## Readiness

**Partially Ready.** Local builds passed with the limitations above. Container execution, database connectivity and credential handling remain unverified.
