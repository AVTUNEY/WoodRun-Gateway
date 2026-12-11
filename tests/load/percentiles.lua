function done(summary, latency, requests)
  io.write(string.format("p99.9 %.0fus\n", latency:percentile(99.9)))
end
