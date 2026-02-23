# Elliptic Dependency – Use Statement and 1-3-1 Rule

## Purpose

This document records how the application uses the `elliptic` (npm) dependency, states that the vulnerable ECDSA code path is not used, and defines the **1-3-1 rule** for vulnerability handling.

---

## Statement on Elliptic Usage

**We use the `elliptic` library in this application but do not use the problematic part.**

- **Package:** `elliptic` (npm), secp256k1 curve.
- **Vulnerability (e.g. Dependabot #74):** ECDSA implementation can produce incorrect signatures when the RFC 6979 interim value `k` has leading zeros, which may lead to secret key exposure or broken transactions under certain conditions.

**What we use from `elliptic`:**

- Curve and point arithmetic: `new EC('secp256k1')`, point addition/multiplication (`.add()`, `.mul()`), comparison (`.eq()`), negation (`.neg()`), and curve order (`.curve.n`).
- Public key decoding only: `keyFromPublic(hex, 'hex').getPublic()`.

**What we do not use:**

- Elliptic’s built-in **ECDSA signing** (the code path that implements RFC 6979 `k` generation and produces the signature). Our MPC signing flow implements its own signature construction (e.g. in `localSignatureService.ts` / `phase7_local_sig`) using BN arithmetic and never calls `elliptic`’s `.sign()`.

**Conclusion:** The vulnerable ECDSA implementation in `elliptic` is not exercised by this application. No patched version of `elliptic` is available; we retain the dependency with this documented use statement and accept the residual dependency risk.

---

## 1-3-1 Assignment: Elliptic Vulnerability

**1 – The problem**

The `elliptic` (npm) dependency is subject to a known vulnerability (e.g. Dependabot #74): its ECDSA implementation can produce incorrect signatures when the RFC 6979 interim value `k` has leading zeros, which may lead to secret key exposure or broken transactions. There is no patched version of `elliptic` available. The application uses `elliptic` in MPC wallet code (curve arithmetic and public key decoding only); it does not use elliptic’s ECDSA signing path.

**3 – Three options to handle it**

1. **Upgrade** – Not possible. No fixed version of `elliptic` exists; all current versions (including 6.6.1) are in scope of the advisory.
2. **Replace** – Migrate to another library (e.g. `@noble/secp256k1` or `@noble/curves`) that provides the same curve and point operations. This requires code changes in `src/lib/services/mpcWallet/services/*`, full regression testing of MPC/keygen/signing flows, and may affect behaviour or performance.
3. **Accept risk with documentation** – Keep `elliptic` as-is, document that the vulnerable ECDSA code path is not used (only curve arithmetic and `keyFromPublic` are used), and record this as an accepted residual dependency risk for audits.

**1 – Recommended action**

**Option 3: Accept risk with documentation.** The vulnerable code path (ECDSA signing in `elliptic`) is not used by this application; only curve math and public key decoding are used. No upgrade is available. Replacing the library is a larger change with non-trivial risk to critical MPC flows. The recommended action is to retain `elliptic`, document this use statement and 1-3-1 assignment, and treat the finding as risk-accepted with mitigation “vulnerable path not in use.” Revisit replacement (Option 2) when capacity allows or if audit requirements change.

---

## References

- Dependabot / GitHub Advisory: Elliptic – cryptographic primitive with risky implementation (e.g. #74).
- Affected versions: all known versions of `elliptic` (e.g. ≤ 6.6.1 per advisory).
- Patched version: **None** (no fix available from the upstream package).
- Internal usage: `src/lib/services/mpcWallet/services/*` (curve and point operations and public key decoding only; no use of ECDSA sign path).
