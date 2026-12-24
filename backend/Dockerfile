# Dùng chung cho hai dự án, chọn bằng DU_AN: TrungTam.Api hoặc TrungTam.TacVu
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG DU_AN
WORKDIR /src
# Chép riêng file dự án để lần sau chỉ sửa code thì không phải tải lại thư viện
COPY ${DU_AN}/${DU_AN}.csproj ${DU_AN}/
RUN dotnet restore ${DU_AN}
COPY ${DU_AN}/ ${DU_AN}/
RUN dotnet publish ${DU_AN} -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
ARG DU_AN
WORKDIR /app
COPY --from=build /app .
ENV TEP_CHAY=${DU_AN}.dll
# Tài khoản app có sẵn trong ảnh, không chạy bằng quyền root
USER app
ENTRYPOINT ["sh", "-c", "exec dotnet $TEP_CHAY \"$@\"", "--"]
