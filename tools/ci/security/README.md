# PR security checks

CodeQL scans JavaScript, TypeScript and Python and publishes code scanning results.
Dependency review checks the dependency changes proposed by each PR.
The PR commit scan redacts findings, including findings in commits that are later amended in the same branch.
All jobs use read-only source access. CodeQL also uploads results to GitHub's code scanning endpoint.
Fork PRs use the regular pull request event.

GitHub runs native secret scanning automatically in public repositories. The repository owner can verify user
alerts and push protection under Settings → Security → Advanced Security. These settings are managed by GitHub.

- [Advanced CodeQL setup](https://docs.github.com/en/code-security/how-tos/find-and-fix-code-vulnerabilities/configure-code-scanning/configuring-advanced-setup-for-code-scanning)
- [Enable native secret scanning alerts](https://docs.github.com/en/code-security/how-tos/secure-your-secrets/detect-secret-leaks/enable-secret-scanning)
- [Dependency Review action](https://github.com/actions/dependency-review-action)
