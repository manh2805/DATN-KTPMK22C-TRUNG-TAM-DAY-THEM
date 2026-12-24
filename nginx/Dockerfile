# Đứng ở thư mục gốc để chép được cả frontend và nginx
FROM node:22-slim AS build
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ .
ENV VITE_API_BASE_URL=/api VITE_TRO_LY_AI_URL=/dich-vu-ai
RUN npm run build

FROM nginx:1.29-alpine
COPY nginx/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /src/dist /usr/share/nginx/html
