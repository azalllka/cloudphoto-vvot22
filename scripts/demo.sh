#!/usr/bin/env bash
set -euo pipefail

# Нужен собранный cloudphoto в PATH, BUCKET и оба AWS-ключа.
mkdir -p /tmp/cloudphoto-demo-photos /tmp/cloudphoto-demo-download
# Скопируйте сюда 2 файла JPG/JPEG перед запуском скрипта.
cloudphoto upload --album "Мой альбом" --path /tmp/cloudphoto-demo-photos
cloudphoto list
cloudphoto list --album "Мой альбом"
cloudphoto download --album "Мой альбом" --path /tmp/cloudphoto-demo-download
cloudphoto mksite
cloudphoto delete --album "Мой альбом"
cloudphoto mksite
