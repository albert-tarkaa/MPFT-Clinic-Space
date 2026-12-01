# Web image: build the React app, then serve the static files with nginx.
# nginx also forwards /api to the API container, so the browser sees ONE origin
# (the session cookie and the CSRF design depend on that).

FROM node:22-alpine AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
RUN npm run build

# The "unprivileged" nginx runs as a non-root user and listens on 8080.
FROM nginxinc/nginx-unprivileged:alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY security-headers.inc /etc/nginx/conf.d/security-headers.inc
COPY --from=build /app/dist /usr/share/nginx/html