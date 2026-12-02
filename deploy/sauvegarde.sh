#!/bin/sh
# Sauvegarde de la base et des photos envoyées. À lancer depuis le dossier du projet, sur le serveur :
#   sh deploy/sauvegarde.sh
# Planification quotidienne (crontab -e) :  0 3 * * * cd /chemin/du/projet && sh deploy/sauvegarde.sh
# Copiez ensuite le dossier "sauvegardes" HORS du serveur.
set -eu
COMPOSE="docker compose -f docker-compose.yml -f docker-compose.prod.yml"
DATE=$(date +%Y-%m-%d_%H%M)
mkdir -p sauvegardes

$COMPOSE exec -T db pg_dump -U maisonm -d maisonm --format=custom > "sauvegardes/base_$DATE.dump"
$COMPOSE exec -T api tar -C /app/wwwroot/images/products/uploads -czf - . > "sauvegardes/photos_$DATE.tar.gz"

# Conserve 30 jours
find sauvegardes -type f -mtime +30 -delete
echo "Sauvegarde terminée : sauvegardes/base_$DATE.dump et sauvegardes/photos_$DATE.tar.gz"

# Restauration (ATTENTION : remplace les données actuelles) :
#   $COMPOSE exec -T db pg_restore -U maisonm -d maisonm --clean --if-exists < sauvegardes/base_XXXX.dump
#   $COMPOSE exec -T api tar -C /app/wwwroot/images/products/uploads -xzf - < sauvegardes/photos_XXXX.tar.gz
