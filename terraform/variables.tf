variable "folder_id" {
  description = "ID каталога Yandex Cloud"
  type        = string
}

variable "bucket_name" {
  description = "Имя бакета; должно совпадать с BUCKET и FQDN фотоархива"
  type        = string
}

variable "domain" {
  description = "Родительский домен, например vvot22.itiscl.ru"
  type        = string
}

variable "cert_id" {
  description = "ID готового сертификата Certificate Manager, пока можно оставить пустым"
  type        = string
  default     = ""
}

# В исходном ТЗ переменная dns_zone_id описана как FQDN сайта,
# хотя имя переменной обычно означает ID зоны. Сохраняем контракт ТЗ.
variable "dns_zone_id" {
  description = "Полное доменное имя сайта, например photos.vvot22.itiscl.ru"
  type        = string
}

variable "existing_zone_name" {
  description = "Имя ранее созданной публичной DNS-зоны Yandex Cloud"
  type        = string
  default     = "vvot22-zone"
}
