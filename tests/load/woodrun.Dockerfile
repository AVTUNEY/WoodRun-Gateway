FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ARG PUBLISH_DIR=publish
COPY ${PUBLISH_DIR}/ .
ENV DOTNET_gcServer=1 \
    WOODRUN_PREFIX=/tmp/woodrun \
    WOODRUN_DATABASE=off \
    WOODRUN_DECLARATIVE_CONFIG=/woodrun.yml \
    WOODRUN_PROXY_LISTEN=0.0.0.0:8000 \
    WOODRUN_ADMIN_LISTEN=off \
    WOODRUN_STATUS_LISTEN=off

FROM runtime AS native
ENTRYPOINT ["./woodrun", "start"]

FROM runtime AS jit
ENTRYPOINT ["dotnet", "woodrun.dll", "start"]
