terraform {
  required_version = ">= 1.5.0"
  required_providers {
    yandex = {
      source  = "yandex-cloud/yandex"
      version = ">= 0.130.0"
    }
  }
}

# Токен берётся провайдером из YC_TOKEN (не записываем секреты в HCL).
provider "yandex" {
  folder_id = var.folder_id
}

# DNS-зона создана в рамках предварительного задания и уже существует.
data "yandex_dns_zone" "existing" {
  name      = var.existing_zone_name
  folder_id = var.folder_id
}

resource "yandex_storage_bucket" "photos" {
  bucket    = var.bucket_name
  folder_id = var.folder_id

  # Веб-сайт доступен всем на чтение объектов; листинг остаётся закрыт.
  anonymous_access_flags {
    read        = true
    list        = false
    config_read = false
  }

  website {
    index_document = "index.html"
    error_document = "error.html"
  }

  # Пока превышена квота сертификатов, cert_id = "".
  # Позже Terraform добавит HTTPS к тому же бакету.
  dynamic "https" {
    for_each = var.cert_id == "" ? [] : [var.cert_id]
    content {
      certificate_id = https.value
    }
  }

  force_destroy = false
}

resource "yandex_dns_recordset" "site" {
  zone_id = data.yandex_dns_zone.existing.id
  name    = "${trimsuffix(var.dns_zone_id, ".")}."
  type    = "CNAME"
  ttl     = 600
  data    = ["${var.bucket_name}.website.yandexcloud.net."]

  lifecycle {
    precondition {
      condition     = endswith(trimsuffix(var.dns_zone_id, "."), ".${trimsuffix(var.domain, ".")}")
      error_message = "dns_zone_id должен быть поддоменом domain."
    }
    precondition {
      condition     = trimsuffix(var.dns_zone_id, ".") == var.bucket_name
      error_message = "bucket_name должен совпадать с FQDN сайта (dns_zone_id)."
    }
  }
}

output "site_domain" {
  value = trimsuffix(var.dns_zone_id, ".")
}

output "bucket_name" {
  value = yandex_storage_bucket.photos.bucket
}
