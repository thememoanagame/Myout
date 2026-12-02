# Stage 05 — Manual homelab Docker Compose deployment

## Goal
Document and provide a minimal Docker Compose example for a manually managed homelab deployment consisting of:
1. Myout, built directly from the repository Git URL using the Dockerfile created in Stage 04.
2. A separate Cloudflare Tunnel container that forwards traffic to Myout over a private Docker network.

The user will manually review and execute Docker Compose commands on the homelab. Do not automate deployment.

## Compose requirements

### Myout service
- Build from the repository URL and the `main` branch, using the root Dockerfile. Use Docker Compose Git build context syntax rather than requiring a prebuilt registry image.
- Run as the non-root user defined by the Dockerfile.
- Expose port 4200 only inside the Docker network. Do not publish a host port.
- Mount a persistent host directory to `/var/lib/myout/artifacts`.
- Support an optional Myout-specific `.env` file for application configuration. This file must be separate from Cloudflare's secret file.
- Set the internal ASP.NET URL to HTTP on port 4200.
- Use a restart policy suitable for a homelab.
- Do not add unrelated services or dependencies.

### Cloudflare Tunnel service
- Use the official `cloudflare/cloudflared` image.
- Run this service explicitly with `user: root`, as requested.
- Use a separate `env_file` containing `TUNNEL_TOKEN=<token>`; never put the token directly in the Compose YAML.
- The token file must be outside version control and have restrictive host permissions (`chmod 600`; owned by the account that runs Docker).
- Keep the Cloudflare token file separate from Myout's optional `.env`.
- Run the named tunnel using the token, with no automatic update behavior inside the container.
- Attach Cloudflared and Myout to the same private Docker network.
- Configure the tunnel's origin service target to `http://myout:4200` (or the actual Compose service DNS name and internal port).
- Do not publish Myout's port to the host or internet.

## Example and operator instructions
- Provide a concise Compose example with the two services and private network.
- Use a Git URL build context targeting `main`; explain that Compose fetches the repository and builds its Dockerfile when the operator runs `docker compose build` / `docker compose up --build`.
- Show the expected directory layout for the Compose file, optional Myout `.env`, and Cloudflare token env file.
- Explain how to create the token file with the exact `TUNNEL_TOKEN=...` key/value format and apply `chmod 600`.
- Explain manual startup, rebuild/update, logs, stop and restart commands.
- Explain that changing the Git branch/ref or pulling a newer revision is an explicit operator action.
- Do not include actual tokens, secrets, or private tunnel identifiers in examples.
- Include a sample `.gitignore` entry for local env/secret files.

## Acceptance criteria
- The example Compose configuration is valid and contains exactly the required Myout and Cloudflared services.
- Cloudflared runs as root and reads its token through its own restricted env file.
- Myout runs non-root, persists temporary artifacts through a volume, and is reachable by Cloudflared on the private network.
- No Myout host port is published.
- No secrets are committed or embedded in Compose.
- The instructions require explicit manual operator commands; no deployment automation is introduced.

## Explicitly out of scope
- Scripts that install/uninstall Docker, Compose, systemd units, or the application.
- systemd service generation.
- CI/CD, GitHub Actions, automatic image updates, registry publishing, Watchtower, Portainer, Terraform, or Ansible.
- Running Cloudflared inside the Myout Compose project as a privileged sidecar beyond the requested separate service definition.
- Production monitoring, alerting, backup systems, or multi-host orchestration.

## Implementation details

### Compose topology (`compose.yaml`)
The root `compose.yaml` defines exactly two services and one private user-defined bridge network:

1. **`myout`**
   - Builds directly from the Git repository context `https://github.com/thememoanagame/Myout.git#main` using the root `Dockerfile` (no container registry required).
   - Preserves the non-root `USER myout` (`10001:10001`) configured in the image without overriding `user:`.
   - Sets `ASPNETCORE_URLS=http://+:4200` (with `ASPNETCORE_HTTP_PORTS` already cleared in the `Dockerfile`) and publishes no host ports.
   - Mounts `./artifacts` to `/var/lib/myout/artifacts` for temporary MP3 and metadata persistence across restarts.
   - Loads optional non-secret application settings from `./.env` with `required: false`.
   - Uses `restart: unless-stopped` and attaches to `myout-net`.
2. **`cloudflared`**
   - Uses the pinned official image `cloudflare/cloudflared:2026.11.2`.
   - Explicitly sets `user: root`, overriding the image default (`65532:65532`) per the homelab requirement.
   - Runs `tunnel --no-autoupdate run` (consuming `TUNNEL_TOKEN` from its container environment with automatic updates disabled).
   - Loads `TUNNEL_TOKEN` exclusively from `./cloudflared.env` (`required: true`), completely separate from Myout's optional `.env` and never embedded in `compose.yaml`.
   - Uses `depends_on: [myout]`, `restart: unless-stopped`, and attaches to `myout-net`.
3. **`myout-net`**
   - User-defined `bridge` network providing isolated internal Docker DNS (`http://myout:4200`) between `cloudflared` and `myout` while allowing required outbound connections (YouTube for `myout` and Cloudflare edge for `cloudflared`).

### Repository hygiene (`.gitignore` and `.dockerignore`)
- `.gitignore` excludes local environment files, Cloudflare token files, and local artifact data without ignoring `compose.yaml`:
  ```gitignore
  # dotenv files and homelab Compose runtime secrets/data
  .env
  .env.*
  *.env
  cloudflared.env
  /artifacts/
  ```
- `.dockerignore` also excludes `**/*.env`, `artifacts`, and `compose.yaml` so local builds never include secrets or runtime media in a build context.

## Operator deployment guide

### 1. Deployment directory layout
Place `compose.yaml` in a dedicated homelab directory (for example `/srv/myout`):

```text
/srv/myout/
├── compose.yaml       # Copied from the repository root
├── cloudflared.env    # Required, mode 0600, contains TUNNEL_TOKEN=<actual-token>
├── .env               # Optional, non-secret Myout overrides only (never Cloudflare secrets)
└── artifacts/         # Persistent host directory owned by 10001:10001, mode 0700
```

### 2. Prepare the persistent artifact directory
Because Myout runs as UID/GID `10001:10001` and enforces mode `0700` on `/var/lib/myout/artifacts`, create and prepare the host directory before starting the stack:

```sh
mkdir -p ./artifacts
sudo chown 10001:10001 ./artifacts
sudo chmod 700 ./artifacts
```

### 3. Create the Cloudflare Tunnel token file
Create `./cloudflared.env` owned by the user running Docker with restrictive `0600` permissions and Docker Compose `KEY=VALUE` syntax:

```sh
umask 077
printf 'TUNNEL_TOKEN=%s\n' '<actual-token>' > ./cloudflared.env
chmod 600 ./cloudflared.env
```

Verify permissions show `-rw-------`:

```sh
ls -la ./cloudflared.env
```

Never commit `cloudflared.env`, never embed the token in `compose.yaml`, and never place `TUNNEL_TOKEN` in Myout's optional `.env`.

### 4. Create the optional Myout `.env` file
Myout works with its defaults without a `.env` file. If you want to override non-secret application settings (for example shorter retention, cleanup interval, or process timeout), create `./.env`:

```dotenv
# Optional Myout configuration (non-secret values only)
Artifacts__Retention=12:00:00
Artifacts__CleanupInterval=00:00:15
MediaEngine__ProcessTimeoutSeconds=1800
```

`Artifacts__Retention` is validated on startup and cannot exceed `12:00:00`.

### 5. Configure the Cloudflare Tunnel public hostname
In Cloudflare Zero Trust (**Networks → Tunnels → `<your-tunnel>` → Public Hostname**):
- Choose the desired public hostname/domain.
- Set **Service Type** to `HTTP`.
- Set **URL** to `myout:4200` (so the resolved origin is `http://myout:4200`).

Cloudflare terminates public HTTPS and forwards requests through `cloudflared` over the private `myout-net` network to `http://myout:4200`.

### 6. Manual operator commands
All deployment lifecycle actions are run manually from the deployment directory:

Validate the resolved Compose configuration before building or starting:
```sh
docker compose config
```

Build the Myout image directly from `https://github.com/thememoanagame/Myout.git#main`:
```sh
docker compose build
```

Start both services in the background:
```sh
docker compose up -d
```

Inspect service status and live logs:
```sh
docker compose ps
docker compose logs -f
```

Restart services (for example after changing `.env` or `cloudflared.env`):
```sh
docker compose restart
# Or recreate containers so updated env_file values are applied:
docker compose up -d --force-recreate
```

Stop and remove containers and the private network (preserving `./artifacts`):
```sh
docker compose down
```

### 7. Deliberate updates from `main`
Rebuilding from `https://github.com/thememoanagame/Myout.git#main` is an **explicit, manual operator action** — there is no automatic polling, Watchtower, or CI/CD pipeline. When you choose to pick up newer commits pushed to `main` (or after changing the branch/ref in `compose.yaml`), fetch and rebuild manually:

```sh
docker compose build --no-cache
docker compose up -d
```

Updating `cloudflared` is likewise a deliberate manual action: update the pinned tag in `compose.yaml`, then run `docker compose pull cloudflared && docker compose up -d`.

## Validation results

Validated on 2026-12-02 on Linux (`x86_64`) with Docker Engine `29.9.3` and Docker Compose `v5.7.0` using an isolated operator staging directory containing a copy of `compose.yaml`, `cloudflared.env` (mode `0600` with a placeholder token), an optional `.env`, and a host-mounted `artifacts/` directory owned by `10001:10001` (`0700`):

1. **`.gitignore` verification:** `git check-ignore -v .env .env.local cloudflared.env myout.env artifacts/sample.mp3 compose.yaml` confirmed `.env`, `.env.local`, `cloudflared.env`, `myout.env`, and `artifacts/sample.mp3` are ignored while `compose.yaml` is tracked.
2. **Compose config validation (without and with optional `.env`):** `docker compose -f <staging>/compose.yaml config` succeeded both without `.env` (`required: false`) and with `.env` (`Artifacts__Retention=06:00:00`), resolving exactly two services (`myout` and `cloudflared`) and one bridge network (`myout-net`), with no published ports, `TUNNEL_TOKEN` loaded only into `cloudflared` from `cloudflared.env`, and `Artifacts__Retention` loaded only into `myout` from `.env`.
3. **Git URL image build:** `docker compose -f <staging>/compose.yaml build` fetched `https://github.com/thememoanagame/Myout.git#main` (`aad7f54c633d449c269746487c3f22f2f6fec14e`) and built the `myout` image cleanly using the root `Dockerfile` in `34.5s`.
4. **Runtime topology and user verification (`docker compose up -d` + `docker inspect` + `docker exec`):**
   - `myout`: `User=myout`, `id` reported `uid=10001(myout) gid=10001(myout)`, `PortBindings={}`, `Ports={"4200/tcp":null}`, `Restart=unless-stopped`, bound `/var/lib/myout/artifacts` (`10001:10001`, mode `700`, verified writable by `myout`), logged `Now listening on: http://[::]:4200`, and contained `ASPNETCORE_URLS=http://+:4200` and `Artifacts__Retention=06:00:00` with no `TUNNEL_TOKEN`.
   - `cloudflared`: `Image=cloudflare/cloudflared:2026.11.2`, `User=root`, `Entrypoint=["cloudflared"]`, `Cmd=["tunnel","--no-autoupdate","run"]`, `PortBindings={}`, `Ports={}`, `Restart=unless-stopped`, and contained `TUNNEL_TOKEN` with no Myout `.env` variables. Logs emitted `Provided Tunnel token is not valid.`, confirming `cloudflared` automatically consumed `TUNNEL_TOKEN` from `cloudflared.env` without embedding secrets in `compose.yaml`.
   - Shared private network: both containers attached to `<project>_myout-net` (`Driver=bridge`, `Internal=false`) with service DNS aliases `myout` and `cloudflared`.
5. **Private network origin reachability:** A peer container attached to `<project>_myout-net` fetched `http://myout:4200/` and received `HTTP 200 text/html; charset=utf-8`.
6. **Clean teardown:** `docker compose -f <staging>/compose.yaml down --rmi local` removed both containers, the private network, and the local validation image cleanly.

## Known limitations
- **Public Cloudflare Tunnel connectivity not tested in Stage 05:** Validation used a non-secret placeholder `TUNNEL_TOKEN` to confirm env-file loading and container configuration; end-to-end public HTTPS access through a real Cloudflare Tunnel token and public hostname is deferred to Stage 06 homelab verification.
- **Git build context reflects pushed `main`:** Because `myout` builds from `https://github.com/thememoanagame/Myout.git#main`, uncommitted local changes are not included until pushed to `main` and rebuilt manually with `docker compose build`.
- **Linux bind-mount permissions:** On Linux hosts, `./artifacts` must be owned by UID/GID `10001:10001` (`chown 10001:10001 ./artifacts && chmod 700 ./artifacts`) before `myout` starts.
- **Docker Compose version:** Optional `env_file` (`required: false`) uses Compose Specification syntax supported by Docker Compose v2.24+ (validated on Compose `v5.7.0`).
