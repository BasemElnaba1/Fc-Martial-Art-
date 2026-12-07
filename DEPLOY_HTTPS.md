# Custom Domain & HTTPS Deployment Guide (FCMartialArt)

This guide configures **FCMartialArt** (`FCStore.Web`, ASP.NET Core 9) behind **Nginx** with free **Let's Encrypt (Certbot)** SSL certificates and automatic HTTP → HTTPS redirection on your VPS (`179.198.217.51`).

> Replace `yourdomain.com` everywhere below with your actual domain name.

---

## 1. Point Your Domain DNS to the Server

In your domain registrar's DNS dashboard (Cloudflare, Namecheap, GoDaddy, etc.), add two **A records**:

| Type | Name / Host | Value / Points To | TTL |
| :--- | :--- | :--- | :--- |
| `A` | `@` | `179.198.217.51` | Auto / 300 |
| `A` | `www` | `179.198.217.51` | Auto / 300 |

Verify propagation from your machine or VPS before running Certbot:

```bash
dig +short yourdomain.com
dig +short www.yourdomain.com
```

Both commands should return `179.198.217.51`.

---

## 2. Update Domain Placeholders & Publish the App

1. Update `yourdomain.com` in `src/FCStore.Web/appsettings.Production.json`:
   ```json
   {
     "Site": {
       "BaseUrl": "https://yourdomain.com",
       "AllowedOrigins": [
         "https://yourdomain.com",
         "https://www.yourdomain.com"
       ]
     },
     "ReverseProxy": {
       "TrustAllProxies": false
     },
     "AllowedHosts": "yourdomain.com;www.yourdomain.com"
   }
   ```
   *(If you put Cloudflare Proxy in front of Nginx, set `"TrustAllProxies": true`.)*

2. Publish the app to `/var/www/fcmartialart`:
   ```bash
   dotnet publish src/FCStore.Web/FCStore.Web.csproj -c Release -o /var/www/fcmartialart
   sudo chown -R www-data:www-data /var/www/fcmartialart
   ```

3. Install and start the systemd service (listens locally on `http://127.0.0.1:5000`):
   ```bash
   sudo cp deploy/systemd/fcmartialart.service /etc/systemd/system/fcmartialart.service
   sudo systemctl daemon-reload
   sudo systemctl enable --now fcmartialart
   sudo systemctl status fcmartialart
   ```

---

## 3. Install Nginx & Certbot and Open Firewall Ports

```bash
sudo apt update
sudo apt install -y nginx certbot python3-certbot-nginx
sudo ufw allow 'Nginx Full'
```

---

## 4. Issue the Let's Encrypt SSL Certificate

First create the webroot directory for ACME challenges:

```bash
sudo mkdir -p /var/www/certbot
```

Issue the certificate for both the root domain and `www`:

```bash
sudo certbot certonly --nginx -d yourdomain.com -d www.yourdomain.com
```

Now install the Nginx config, replacing `yourdomain.com` with your real domain:

```bash
sudo sed 's/yourdomain.com/YOUR_REAL_DOMAIN.com/g' deploy/nginx/fcmartialart.conf | sudo tee /etc/nginx/sites-available/fcmartialart.conf > /dev/null
sudo ln -sf /etc/nginx/sites-available/fcmartialart.conf /etc/nginx/sites-enabled/fcmartialart.conf
sudo rm -f /etc/nginx/sites-enabled/default
sudo nginx -t
sudo systemctl reload nginx
```

---

## 5. Verify HTTPS, Redirects, & Auto-Renewal

1. Confirm HTTP redirects to HTTPS (`301 Moved Permanently`):
   ```bash
   curl -I http://yourdomain.com
   ```
2. Confirm HTTPS serves the app (`200 OK`) with HSTS header:
   ```bash
   curl -I https://yourdomain.com
   ```
3. Test automatic certificate renewal:
   ```bash
   sudo certbot renew --dry-run
   ```
