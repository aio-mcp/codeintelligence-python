# Python Security & Defensive Programming

Treat all external input as untrusted until validated. Validate at trust boundaries and use safe library APIs instead of custom security code.

## Validate input and trust boundaries

Sources needing validation: HTTP JSON/query/headers/cookies, file uploads, environment variables, message queues, CLI args, database documents and third-party API responses. Use schema validation (pydantic, marshmallow, dataclasses with validators) or explicit parsing; do not rely on type hints at runtime. Enforce size/depth limits and reject unknown fields where appropriate.

## Injection and dangerous APIs

- **SQL**: use parameterised queries/ORM placeholders; never format user input into SQL strings.
- **OS commands**: prefer `subprocess.run([...], shell=False)` with argument lists; avoid `shell=True` and allow-list commands. Never concatenate user input into shell strings.
- **Path traversal**: resolve paths with `pathlib.Path.resolve()` and verify they remain under an allowed root before file access.
- **Code execution**: avoid `eval`, `exec`, `compile` on untrusted input; use `ast.literal_eval` only for literals. Avoid dynamic imports driven directly by user input.
- **Templates/HTML**: use auto-escaping template engines; do not build HTML with untrusted interpolation. Sanitise rich HTML with a maintained library.
- **SSRF**: validate outbound URLs/hosts, allow-list schemes/hosts and block private/link-local metadata addresses for user-supplied URLs.
- **XXE/XML**: disable external entities when parsing XML (`defusedxml` recommended).

## Safe deserialisation

Never unpickle data from untrusted sources; `pickle`, `marshal`, `shelve` and `yaml.load` (unsafe loader) can execute code. Use JSON or safe schemas; for YAML use `yaml.safe_load`. Validate deserialised shapes before use.

## Secrets, configuration and crypto

- Keep secrets out of source code and logs; load from environment/secret manager. Avoid committing `.env` or credentials.
- Use established libraries (`secrets`, `hashlib`, `hmac`, `cryptography`) for random tokens, password hashing (argon2/bcrypt/scrypt) and encryption. Do not use `random` for security tokens or invent crypto.
- Verify TLS certificates; do not disable verification. Sign/verify tokens with validated libraries and check expiry/audience/issuer.

## Authentication, authorization and logging

Authenticate centrally and authorize every resource access server-side; never trust client-supplied user IDs/roles/prices. Avoid leaking stack traces, SQL, file paths or secrets in responses; return safe error messages and correlation IDs. Log with redaction of tokens/passwords/personal data.

## Dependency and configuration security

Use lockfiles, review dependency updates, run audit tooling (`pip-audit`, `uv audit`, Dependabot) and avoid installing untrusted packages/scripts. Secure defaults: debug off in production, restricted CORS, secure cookie flags, least-privilege credentials.

## Validation

- Trust boundaries validate input and reject invalid shapes; negative tests exist.
- No dangerous sinks receive untrusted input.
- Secrets are not committed/logged/exposed; crypto uses standard libraries.
- Dependency audit and security config are reviewed and passing.
