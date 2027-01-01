#!/usr/bin/env bash
set -euo pipefail

APP=/opt/bale-server
SETTINGS=/etc/bale-server
DATA=/var/lib/bale-server
UNITS=/etc/systemd/system
SITES=/etc/nginx
DAILY=/etc/cron.daily
COMMANDS=/usr/local/bin
GAMES=/var/www/bale-games
ACCOUNT=bale-server
PORT=8080
NODE_MIRROR=${NODE_MIRROR:-https://nodejs.org/dist}
SOURCE=$(cd "$(dirname "$0")" && pwd)
DOMAIN=${1:-}
CONFIG=${2:-}

stop() {
  echo "$1" >&2
  exit 1
}

[[ $EUID -eq 0 ]] || stop "Run it with sudo."
[[ $DOMAIN =~ ^[A-Za-z0-9.-]+\.[A-Za-z]+$ ]] || stop "Usage: sudo bash setup.sh api.example.com [config.json]"
[[ -z $CONFIG || -f $CONFIG ]] || stop "$CONFIG was not found."
command -v apt-get > /dev/null || stop "This script needs Ubuntu or Debian."

node_ready() {
  command -v node > /dev/null && node -e 'const [a, b] = process.versions.node.split(".").map(Number); process.exit(a > 22 || (a === 22 && b >= 13) ? 0 : 1)'
}

install_node() {
  local cpu folder name
  case $(uname -m) in
    x86_64) cpu=x64 ;;
    aarch64) cpu=arm64 ;;
    *) stop "Install Node.js 22.13 or newer, then run this again." ;;
  esac
  folder=$(mktemp -d)
  curl -fsSL "$NODE_MIRROR/latest-v22.x/SHASUMS256.txt" -o "$folder/sums" || stop "Node.js could not be downloaded. Install 22.13 or newer yourself or set NODE_MIRROR, then run this again."
  name=$(awk -v end="-linux-$cpu.tar.xz" 'index($2, end) { print $2 }' "$folder/sums")
  curl -fsSL "$NODE_MIRROR/latest-v22.x/$name" -o "$folder/$name"
  (cd "$folder" && grep " $name\$" sums | sha256sum -c --quiet -)
  tar -xJf "$folder/$name" -C /usr/local --strip-components=1 --no-same-owner
  rm -r "$folder"
  hash -r
}

echo "Installing what the server needs..."
apt-get update -qq
apt-get install -y -qq curl ca-certificates xz-utils rsync nginx certbot python3-certbot-nginx > /dev/null
node_ready || install_node

id "$ACCOUNT" > /dev/null 2>&1 || useradd --system --home-dir "$DATA" --shell /usr/sbin/nologin "$ACCOUNT"
mkdir -p "$APP" "$SETTINGS" "$DATA"
rm -rf "$APP/src"
cp -R "$SOURCE/src" "$SOURCE/package.json" "$APP/"
chown "$ACCOUNT:$ACCOUNT" "$DATA"
chmod 700 "$DATA"

if [[ -n $CONFIG ]]; then
  if [[ -f $SETTINGS/config.json ]]; then
    cp "$SETTINGS/config.json" "$SETTINGS/config.previous.json"
    node "$APP/src/merge.mjs" "$SETTINGS/config.previous.json" "$CONFIG" > "$SETTINGS/config.next.json"
    [[ -s $SETTINGS/config.next.json ]] || stop "The new settings could not be added. Nothing was changed."
    mv "$SETTINGS/config.next.json" "$SETTINGS/config.json"
  else
    cp "$CONFIG" "$SETTINGS/config.json"
  fi
elif [[ ! -f $SETTINGS/config.json ]]; then
  cp "$SOURCE/config.example.json" "$SETTINGS/config.json"
fi
chmod 644 "$SETTINGS/config.json"

touch "$SETTINGS/tokens.env"
chmod 600 "$SETTINGS/tokens.env"
for name in $(grep -o '"env:[A-Za-z0-9_]*"' "$SETTINGS/config.json" | tr -d '"' | cut -d: -f2 | sort -u); do
  if grep -q "^$name=" "$SETTINGS/tokens.env"; then
    continue
  fi
  read -rsp "Paste $name (it stays hidden), or press Enter to skip: " value < /dev/tty
  echo
  if [[ -z $value ]]; then
    continue
  fi
  [[ $value =~ ^[A-Za-z0-9:_-]+$ ]] || stop "That does not look like a token. Run this again."
  echo "$name=$value" >> "$SETTINGS/tokens.env"
done

cat > "$UNITS/bale-server.service" << UNIT
[Unit]
Description=Bale games server
After=network-online.target
Wants=network-online.target
StartLimitIntervalSec=0

[Service]
User=$ACCOUNT
WorkingDirectory=$DATA
EnvironmentFile=$SETTINGS/tokens.env
ExecStart=$(command -v node) $APP/src/main.mjs $SETTINGS/config.json
Restart=always
RestartSec=5
NoNewPrivileges=true
ProtectSystem=strict
ProtectHome=true
PrivateTmp=true
ReadWritePaths=$DATA

[Install]
WantedBy=multi-user.target
UNIT

cat > "$COMMANDS/bale-server-check" << CHECK
#!/usr/bin/env bash
set -a
. $SETTINGS/tokens.env
set +a
exec $(command -v node) $APP/src/check.mjs $SETTINGS/config.json
CHECK
cat > "$COMMANDS/bale-server-post" << POST
#!/usr/bin/env bash
set -a
. $SETTINGS/tokens.env
set +a
exec $(command -v node) $APP/src/post.mjs $SETTINGS/config.json "\$@"
POST
cat > "$COMMANDS/bale-server-errors" << ERRORS
#!/usr/bin/env bash
cd $DATA
exec runuser -u $ACCOUNT -- $(command -v node) $APP/src/errors.mjs $SETTINGS/config.json "\$@"
ERRORS
chmod 755 "$COMMANDS/bale-server-check" "$COMMANDS/bale-server-post" "$COMMANDS/bale-server-errors"

GAME_IDS=$(node -e 'console.log(Object.keys(JSON.parse(require("fs").readFileSync(process.argv[1], "utf8")).games ?? {}).filter(id => /^[A-Za-z0-9_-]+$/.test(id)).join(" "))' "$SETTINGS/config.json")
mkdir -p "$GAMES/play"
chmod 755 "$GAMES" "$GAMES/play"
for id in $GAME_IDS; do
  if [[ ! -d $GAMES/play/$id ]]; then
    mkdir "$GAMES/play/$id"
    chmod 755 "$GAMES/play/$id"
    chown "${SUDO_USER:-root}" "$GAMES/play/$id"
  fi
done

mkdir -p "$SITES/snippets"
cat > "$SITES/snippets/bale-games.conf" << PAGES
location /play/ {
  root $GAMES;
  index index.html;
  expires -1;
}

location ~ ^/play/[^/]+/(Build|StreamingAssets-[0-9a-f]+)/ {
  root $GAMES;
  expires 1y;
  gzip on;
  gzip_types application/javascript text/javascript application/json;

  location ~ \.js\.br\$ {
    types { }
    default_type application/javascript;
    gzip off;
    add_header Content-Encoding br;
  }

  location ~ \.wasm\.br\$ {
    types { }
    default_type application/wasm;
    gzip off;
    add_header Content-Encoding br;
  }

  location ~ \.br\$ {
    types { }
    default_type application/octet-stream;
    gzip off;
    add_header Content-Encoding br;
  }

  location ~ \.wasm\$ {
    types { }
    default_type application/wasm;
  }
}
PAGES

cat > "$DAILY/bale-games-clean" << CLEAN
#!/usr/bin/env bash
for page in $GAMES/play/*/index.html; do
  [[ -f \$page ]] || continue
  folder=\$(dirname "\$page")
  find "\$folder/Build" -type f -ctime +7 2> /dev/null | while IFS= read -r file; do
    grep -qF "\$(basename "\$file")" "\$page" || rm -f "\$file"
  done
  find "\$folder" -maxdepth 1 -type d -name "StreamingAssets-*" -ctime +7 | while IFS= read -r old; do
    grep -qF "\$(basename "\$old")" "\$page" || rm -rf "\$old"
  done
done
CLEAN
chmod 755 "$DAILY/bale-games-clean"

if [[ ! -f $SITES/sites-available/bale-server ]]; then
  cat > "$SITES/sites-available/bale-server" << SITE
server {
  listen 80;
  server_name $DOMAIN;
  client_max_body_size 1m;
  include $SITES/snippets/bale-games.conf;

  location / {
    proxy_pass http://127.0.0.1:$PORT;
    proxy_read_timeout 30s;
  }
}
SITE
  ln -sf "$SITES/sites-available/bale-server" "$SITES/sites-enabled/bale-server"
elif ! grep -q "snippets/bale-games.conf" "$SITES/sites-available/bale-server"; then
  cp "$SITES/sites-available/bale-server" "$SETTINGS/site.previous"
  awk -v line="  include $SITES/snippets/bale-games.conf;" '{ print } /server_name/ && !done { print line; done = 1 }' "$SETTINGS/site.previous" > "$SITES/sites-available/bale-server"
fi
nginx -t -q
systemctl reload nginx

systemctl daemon-reload
systemctl enable --quiet bale-server

if [[ ! -d /etc/letsencrypt/live/$DOMAIN ]]; then
  echo "Getting the HTTPS certificate. $DOMAIN must already point to this server."
  certbot --nginx -d "$DOMAIN" --redirect < /dev/tty || echo "No certificate yet. Point $DOMAIN to this server, then run this again."
fi

if bale-server-check; then
  systemctl restart bale-server
  sleep 2
  curl -fsS "http://127.0.0.1:$PORT/health" > /dev/null || stop "The server did not start. See: journalctl -u bale-server"
  echo "The server is running: https://$DOMAIN"
  for id in $GAME_IDS; do
    echo "$id"
    echo "  web address: https://$DOMAIN/play/$id/"
    echo "  upload to:   ${SUDO_USER:-root}@$DOMAIN:$GAMES/play/$id/"
  done
else
  echo "Fix the lines above in $SETTINGS/config.json, then run this again."
  exit 1
fi
