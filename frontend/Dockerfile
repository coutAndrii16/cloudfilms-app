# Dockerfile для фронтенду: збірка SPA, статика + nginx (unprivileged)
FROM node:24.18.0-alpine AS build
WORKDIR /app

COPY frontend/package.json frontend/package-lock.json frontend/.npmrc ./
RUN npm ci --ignore-scripts

COPY frontend/ ./
RUN npm run build

FROM nginxinc/nginx-unprivileged:1.29.3-alpine AS runtime
COPY --from=build /app/dist /usr/share/nginx/html
COPY frontend/nginx.conf /etc/nginx/conf.d/default.conf
EXPOSE 8080
