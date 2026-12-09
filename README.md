# FoodBridge

FoodBridge connects food donors with recipients and volunteers. The application uses ASP.NET Core MVC and SignalR, PostgreSQL with PostGIS, Docker Compose, and Nagios.

## Architecture

- **Web app:** `src/FoodBridge.Web` contains role based donor, recipient, volunteer, and admin workflows. SignalR tracking is available at `/hubs/tracking`.
- **Database:** PostgreSQL 16 with PostGIS 3.4 stores identity, food listings, claims, delivery tasks, and geospatial locations.
- **Monitoring:** Nagios checks the web app's database health endpoint and PostgreSQL connectivity. The Nagios dashboard is bound to the host loopback interface.
- **AWS entry point:** Caddy terminates HTTPS and proxies public traffic to the web app. The app, database, and Nagios ports are not published publicly.
- **Deployment:** Ansible provisions an Ubuntu EC2 host, installs Docker, configures UFW, writes the production environment file, and starts the Compose stack.

## Run locally

1. Copy the development environment file:

   ```bash
   cp .env.example .env
   ```

   Add `GOOGLE_MAPS_API_KEY` if you want Google Maps features; the app has a fallback map without one.

2. Make the Nagios check script executable and start the local services:

   ```bash
   chmod +x monitoring/nagios/check_foodbridge.sh
   docker compose up -d --build
   ```

3. Open the web app at `http://localhost:<WEB_PORT>` and Nagios at `http://localhost:<NAGIOS_PORT>`. These ports come from `.env` (the checked-in example uses 8080 and 8081; this workspace's `.env` uses 8082 and 8081). Nagios credentials are `NAGIOS_USER` and `NAGIOS_PASS` from `.env`.

The development environment seeds demo users with password `Password123!` and sample listings. Demo data is only created when `ASPNETCORE_ENVIRONMENT=Development`. The database is not published on a host port; use `docker compose exec db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'` if you need a local SQL shell.

## Deploy to AWS EC2

This is a **single EC2 deployment**. Use a fresh Ubuntu x86_64 instance. The Ansible Docker repository configuration targets x86_64, and the Nagios image is pinned to `jasonrivers/nagios:4.5.12` for `linux/amd64`. Docker Desktop on an ARM Mac runs that image with emulation; an x86_64 EC2 host runs it natively.

### 1. Prepare the AWS instance and DuckDNS

- Associate an Elastic IP with the instance, then create `ecowaste.duckdns.org` in DuckDNS and set its IPv4 address to the Elastic IP. A regular EC2 public IPv4 can change after a stop/start; an Elastic IP keeps the DNS target stable.
- Configure the EC2 security group to allow inbound TCP **80 and 443** from users. Allow TCP **22 only from your administrator IP/CIDR**. Do not open **5432**, **8080**, or **8081** to the internet.
- Keep the instance's outbound internet access available so Docker can pull images and Caddy can obtain and renew its TLS certificate.

AWS recommends restricting SSH to known source IP ranges; HTTP and HTTPS are the public web ports for this setup. [EC2 security group guidance](https://docs.aws.amazon.com/AWSEC2/latest/UserGuide/security-group-rules-reference.html) [EC2 public IP behavior](https://docs.aws.amazon.com/AWSEC2/latest/UserGuide/how-ec2-instance-stop-start-works.html)

This repository uses **Caddy**, not host Nginx, for its reverse proxy. Set `domain` to `ecowaste.duckdns.org` in Ansible variables. The production Compose profile publishes Caddy on ports 80/443; Caddy proxies to the web container, obtains and renews a public certificate automatically, and redirects HTTP to HTTPS. [Caddy automatic HTTPS](https://caddyserver.com/docs/automatic-https)

For this setup, do **not** also install Nginx or Certbot on the host: they would compete with the Caddy container for ports 80 and 443. Nagios stays private; access it through an SSH tunnel (step 4).

### 2. Prepare Ansible and encrypted settings

Install Ansible on your workstation and install the required collections:

```bash
ansible-galaxy collection install -r ansible/requirements.yml
cp ansible/inventory.ini.example ansible/inventory.ini
cp ansible/group_vars/all.yml.example ansible/group_vars/all.yml
```

Edit `ansible/inventory.ini` with the EC2 public DNS name/IP and SSH key. Edit `ansible/group_vars/all.yml` with:

- `domain`: `ecowaste.duckdns.org`, after DuckDNS points it at the EC2 Elastic IP.
- `ssh_allowed_cidr`: your public IP in CIDR form, such as `203.0.113.10/32`.
- Unique random values for `postgres_password`, `nagios_pass`, and `bootstrap_admin_password`.
- `bootstrap_admin_email`: the first administrator's real email.
- `google_maps_api_key` if Google Maps is required.

The initial administrator password must be at least 16 characters and contain uppercase, lowercase, numeric, and non-alphanumeric characters. Generate each secret separately; for example, `openssl rand -base64 36` produces a high-entropy value. Check the administrator password against the character requirements before using it.

Encrypt the deployment variables before deploying. Keep the vault password and SSH private key outside this repository:

```bash
ansible-vault encrypt ansible/group_vars/all.yml
ansible-playbook -i ansible/inventory.ini ansible/site.yml --ask-vault-pass
```

The playbook checks for placeholder secrets and restricts SSH in UFW to `ssh_allowed_cidr`. It creates the initial admin account from the supplied credentials, then clears the one-time password from the EC2 `.env` file and recreates the web container. Production does not create the public demo accounts.

### 3. Verify the deployment

- Open `https://ecowaste.duckdns.org` and sign in using `bootstrap_admin_email` and `bootstrap_admin_password`.
- Check `https://ecowaste.duckdns.org/health/nagios`; it should report the web app and database as healthy.
- In Nagios, confirm the FoodBridge web health and database services are `OK`.

### 4. Open Nagios privately

From your workstation, create an SSH tunnel:

```bash
ssh -i ~/Downloads/EC2_Ecowaste.pem -L 18081:127.0.0.1:8081 ubuntu@<your-ec2-public-dns-or-ip>
```

While that session is open, visit `http://localhost:18081` and sign in with `nagios_user` and `nagios_pass` from the encrypted Ansible variables. The local port is `18081` to avoid conflicts; Nagios remains on port `8081` on the EC2 host and is not publicly exposed.

## Operational notes

- PostgreSQL data and ASP.NET Data Protection keys use persistent Docker volumes. Protect the EC2 EBS volume and establish encrypted database backups before storing real donation or user data; this repository does not configure automated backups.
- The app currently creates its initial schema with EF Core `EnsureCreated`. It supports a fresh single-instance deployment, but schema changes need a migration plan before upgrading a live database.
- This single EC2 setup is not highly available. For larger or production-critical use, plan managed database hosting, automated backups, monitoring/alerting, and a multi-instance deployment separately.
