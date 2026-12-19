# cloudphoto

Домашнее задание № 1 по облачным технологиям — фотоархив на Yandex Object Storage.

Программа написана на C# (.NET 8). Через CLI можно загружать, скачивать и удалять фотографии, просматривать альбомы и создавать страницы сайта.

Сайт: https://photos.vvot22.itiscl.ru/

## Сборка

Нужен .NET 8 SDK. Из корня проекта:

```bash
dotnet restore src/CloudPhoto/CloudPhoto.csproj
dotnet publish src/CloudPhoto/CloudPhoto.csproj -c Release -r linux-x64 --self-contained true -p:PublishSingleFile=true -p:EnableProjectDataOnBuild=false -o dist/linux-x64
```

Готовый файл для Linux x86_64 — `dist/linux-x64/cloudphoto`.

## Настройка

Для работы с Object Storage используются переменные окружения:

```bash
export BUCKET="photos.vvot22.itiscl.ru"
export AWS_ACCESS_KEY_ID="<идентификатор ключа>"
export AWS_SECRET_ACCESS_KEY="<секретный ключ>"
```

Это статический ключ сервисного аккаунта с правами на Object Storage. В программе используется endpoint `https://s3.yandexcloud.net`, регион `ru-central1`. Файл конфигурации для CLI не нужен.

Пример команд (на Linux после сборки):

```bash
./dist/linux-x64/cloudphoto upload --album "Мой альбом" --path ./photos
./dist/linux-x64/cloudphoto list
./dist/linux-x64/cloudphoto list --album "Мой альбом"
./dist/linux-x64/cloudphoto download --album "Мой альбом" --path ./downloaded
./dist/linux-x64/cloudphoto delete --album "Мой альбом" --photo "photo.jpg"
./dist/linux-x64/cloudphoto delete --album "Мой альбом"
./dist/linux-x64/cloudphoto mksite
```

Для `download` целевой каталог нужно создать заранее. После изменения фотографий сайт обновляется командой `mksite`.

## Хранение данных

Для альбомов и фотографий использована следующая схема ключей Object Storage:

```text
albums/<HEX имени альбома>/.album
albums/<HEX имени альбома>/photos/<HEX имени файла>
index.html
error.html
album1.html, album2.html, ...
```

Имена альбомов и файлов переводятся в байты UTF-8 и записываются в HEX. Это позволяет сохранять русские буквы, пробелы и регистр, а также сортировать имена по байтам UTF-8. Фотографии с одинаковыми именами в разных альбомах не конфликтуют.

Объект `.album` хранит сам факт существования альбома, поэтому альбом остаётся даже без фотографий. HTML-страницы лежат отдельно от фотографий в корне бакета и формируются командой `mksite`.

## Развёртывание сайта

Для инфраструктуры используется Terraform: он создаёт бакет, DNS-запись CNAME и подключает сертификат Let's Encrypt из Certificate Manager. DNS-зона `vvot22.itiscl.ru` была создана заранее.

В `terraform/terraform.tfvars` указываются `folder_id`, `bucket_name`, `domain`, `dns_zone_id`, `cert_id`. Сам файл с настройками не добавляется в Git.

```bash
cd terraform
cp terraform.tfvars.example terraform.tfvars
# заполнить terraform.tfvars
export YC_TOKEN="$(yc iam create-token)"
terraform init
terraform apply
```

После развёртывания фотографии загружаются через `cloudphoto`, а страницы сайта создаются командой `mksite`.
