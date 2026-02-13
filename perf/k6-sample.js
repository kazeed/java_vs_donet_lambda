import http from 'k6/http';
import { check } from 'k6';

export const options = {
  scenarios: {
    dotnet: { executor: 'constant-vus', vus: 20, duration: '30s', exec: 'dotnetTest' },
    java: { executor: 'constant-vus', vus: 20, duration: '30s', exec: 'javaTest' }
  }
};

const token = 'Bearer eyJhbGciOiJub25lIn0.eyJzdWIiOiJiZW5jaC11c2VyIn0.';

function payload() {
  return JSON.stringify({
    id: '550e8400-e29b-41d4-a716-446655440000',
    period_start: new Date().toISOString(),
    period_end: new Date(Date.now() + 3600_000).toISOString(),
    report_name: 'bench'
  });
}

export function dotnetTest() {
  const res = http.post(`${__ENV.DOTNET_URL}/sample/dotnet`, payload(), {
    headers: { 'Content-Type': 'application/json', Authorization: token, 'Idempotency-Key': `${__VU}-${__ITER}` }
  });
  check(res, { 'dotnet status 200': (r) => r.status === 200 });
}

export function javaTest() {
  const res = http.post(`${__ENV.JAVA_URL}/sample/java`, payload(), {
    headers: { 'Content-Type': 'application/json', Authorization: token, 'Idempotency-Key': `${__VU}-${__ITER}` }
  });
  check(res, { 'java status 200': (r) => r.status === 200 });
}
