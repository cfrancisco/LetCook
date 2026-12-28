#!/usr/bin/env bash
# Gera uma imagem Docker do Unity com um cliente de licença mais novo.
#
# Por quê: o editor 2022.3.5f1 vem com o Unity.Licensing.Client 1.12.1, que não
# tem a opção --include-personal. Sem ela, a ativação pela conta Unity
# (UNITY_EMAIL/UNITY_PASSWORD) não recebe a licença Personal ("No seat available").
# O arquivo .ulf também não serve, porque fica preso à máquina onde foi gerado.
# O editor 2022.3.62f1 traz o cliente 1.16.2, que tem a opção. Este script copia
# só a pasta do cliente de licença dessa imagem para dentro da imagem do 2022.3.5f1,
# sem mudar a versão do editor usada pelo projeto.
#
# Uso: imagem-unity-licenca.sh <imagem-base> <tag-da-imagem-gerada>
# Ex.: imagem-unity-licenca.sh unityci/editor:ubuntu-2022.3.5f1-linux-il2cpp-3 letscook/unity-testes:local
set -euo pipefail

BASE_IMAGE="$1"
OUTPUT_TAG="$2"

# Camada com o editor da imagem unityci/editor:ubuntu-2022.3.62f1-linux-il2cpp-3,
# fixada pelo digest e conferida abaixo. Contém o Unity.Licensing.Client 1.16.2.
CLIENT_REPO="unityci/editor"
CLIENT_LAYER="sha256:4511a56d0ceec6849afddf3526fbf364e26423fe551c5e37e9ca1776b8d74d3f"
CLIENT_PATH="opt/unity/Editor/Data/Resources/Licensing/Client"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

echo "Baixando o cliente de licença do Unity 2022.3.62f1 (só essa pasta é extraída)..."
token="$(curl -fsS "https://auth.docker.io/token?service=registry.docker.io&scope=repository:${CLIENT_REPO}:pull" \
  | python3 -c 'import json,sys; print(json.load(sys.stdin)["token"])')"

mkdir -p "$work/extraido"
curl -fsSL -H "Authorization: Bearer ${token}" \
  "https://registry-1.docker.io/v2/${CLIENT_REPO}/blobs/${CLIENT_LAYER}" \
  | python3 -c '
import hashlib, sys
h = hashlib.sha256()
while True:
    bloco = sys.stdin.buffer.read(1 << 20)
    if not bloco:
        break
    h.update(bloco)
    sys.stdout.buffer.write(bloco)
open(sys.argv[1], "w").write(h.hexdigest())
' "$work/sha" \
  | tar -xz -C "$work/extraido" --wildcards "${CLIENT_PATH}/*"

recebido="sha256:$(cat "$work/sha")"
if [ "$recebido" != "$CLIENT_LAYER" ]; then
  echo "::error::A camada baixada não confere: esperado ${CLIENT_LAYER}, recebido ${recebido}"
  exit 1
fi

if [ ! -f "$work/extraido/${CLIENT_PATH}/Unity.Licensing.Client" ]; then
  echo "::error::O cliente de licença não foi encontrado na camada baixada."
  exit 1
fi

mv "$work/extraido/${CLIENT_PATH}" "$work/Client"
cat > "$work/Dockerfile" <<DOCKERFILE
FROM ${BASE_IMAGE}
RUN rm -rf /${CLIENT_PATH}
COPY Client /${CLIENT_PATH}
RUN chmod +x /${CLIENT_PATH}/Unity.Licensing.Client
DOCKERFILE

echo "Montando ${OUTPUT_TAG} a partir de ${BASE_IMAGE}..."
docker build --pull -t "$OUTPUT_TAG" "$work"
echo "Imagem pronta: ${OUTPUT_TAG}"
