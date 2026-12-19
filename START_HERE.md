# Начало работы в VS Code (Mac)

1. Распакуйте архив `cloudphoto_vvot22.zip`.
2. В VS Code откройте распакованную папку **cloudphoto_vvot22**, а не отдельный `.cs`.
3. Откройте **Terminal → New Terminal**.
4. Проверьте SDK: `dotnet --version` (нужен .NET 8 или совместимый SDK).
5. Выполните `dotnet restore src/CloudPhoto/CloudPhoto.csproj`.
6. Выполните `dotnet build src/CloudPhoto/CloudPhoto.csproj`.
7. До создания бакета и получения ключей проверить реальную работу с S3 нельзя.
8. Когда бакет и ключи будут готовы, экспортируйте 3 переменные из README и выполните `dotnet run --project src/CloudPhoto -- list`.

**Никаких ключей в чат присылать не нужно.**

Terraform-файлы находятся в `terraform/`. `cert_id` временно пустой из-за квоты учебного облака.
