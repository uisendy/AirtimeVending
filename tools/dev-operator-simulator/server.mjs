import http from "node:http";
import crypto from "node:crypto";

const port = Number(process.env.PORT ?? 8081);
const committed = new Map();

function json(res, statusCode, body) {
  res.writeHead(statusCode, { "content-type": "application/json" });
  res.end(JSON.stringify(body));
}

const server = http.createServer(async (req, res) => {
  if (req.method !== "POST" || req.url !== "/vends") {
    json(res, 404, { message: "not found" });
    return;
  }

  let raw = "";
  for await (const chunk of req) raw += chunk;

  let body;
  try {
    body = JSON.parse(raw);
  } catch {
    json(res, 400, { status: "failed", code: "BAD_JSON", message: "invalid json" });
    return;
  }

  const suffix = String(body.msisdn ?? "").slice(-4);
  const reference = committed.get(body.clientReference) ?? `OP-${crypto.randomUUID()}`;

  // 1111: explicit, definite rejection.
  if (suffix === "1111") {
    json(res, 400, { status: "failed", code: "REJECTED", message: "deterministic development rejection" });
    return;
  }

  // 2222: commit first, then respond after the API timeout. This exercises indeterminate outcomes.
  if (suffix === "2222") {
    committed.set(body.clientReference, reference);
    await new Promise(resolve => setTimeout(resolve, 5000));
    json(res, 200, { status: "success", operatorReference: reference });
    return;
  }

  // 3333: malformed success response.
  if (suffix === "3333") {
    res.writeHead(200, { "content-type": "application/json" });
    res.end("{ definitely-not-json");
    return;
  }

  // 4444: server-side failure; whether it committed is intentionally unknowable.
  if (suffix === "4444") {
    json(res, 503, { message: "temporary operator outage" });
    return;
  }

  committed.set(body.clientReference, reference);
  json(res, 200, { status: "success", operatorReference: reference });
});

server.listen(port, "0.0.0.0", () => {
  console.log(`Development operator simulator listening on ${port}`);
});
