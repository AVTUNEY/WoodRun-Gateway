FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY publish/ .
ENV DOTNET_gcServer=1
ENTRYPOINT ["dotnet", "BareProxy.dll"]
