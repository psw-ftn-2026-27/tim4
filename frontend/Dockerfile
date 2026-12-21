# Two stages: Node builds the Angular application, and only the built static files move to
# a small nginx image. Node, node_modules and the sources never reach the final image.

FROM node:22-alpine AS build
WORKDIR /src

# Package files first, so the npm ci layer is reused while only source code changes.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npm run build


FROM nginx:stable-alpine AS final

# The nginx image fills in ${BACKEND_URL} from the environment when the container starts.
COPY nginx.conf.template /etc/nginx/templates/default.conf.template
COPY --from=build /src/dist/explorer/browser /usr/share/nginx/html

EXPOSE 80
