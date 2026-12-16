# syntax=docker/dockerfile:1

# Faza 1 (build): Node instalira pakete i pravi produkcioni build. Ova faza ne ulazi u finalnu sliku.
FROM node:22-alpine AS build
WORKDIR /src

# Prvo samo spisak paketa, pa instalacija. Dok se ova dva fajla ne promene,
# Docker ponovo koristi keširan sloj sa instaliranim paketima.
COPY package.json package-lock.json ./
RUN npm ci

# Zatim ostatak izvornog koda i build (podrazumevana konfiguracija je production).
COPY . .
RUN npm run build

# Faza 2 (final): samo nginx, izgrađeni fajlovi i konfiguracija, bez Node-a i izvornog koda.
FROM nginx:1.29-alpine AS final
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/dist/explorer/browser /usr/share/nginx/html
