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
