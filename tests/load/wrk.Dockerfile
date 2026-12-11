FROM alpine:3.21
RUN apk add --no-cache wrk
ENTRYPOINT ["wrk"]
