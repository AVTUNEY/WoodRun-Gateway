# Security policy

Report a suspected vulnerability privately using **Security → Report a vulnerability** in the WoodRun-Gateway repository. This sends a draft advisory to the repository maintainers. [Open a private vulnerability report](https://github.com/AVTUNEY/WoodRun-Gateway/security/advisories/new)

Include the affected release or commit, deployment mode, required configuration, observed impact, and a minimal example using synthetic data. Keep customer traffic, live credentials, private keys, and unpublished vulnerability details out of public issues.

Reports concerning the current 0.1 release and the main branch are welcome. The maintainer will use the private advisory to coordinate verification, any fix, and disclosure. Operators can follow published advisories in the repository’s Security tab.

The Admin API controls gateway configuration. Bind it to loopback or a protected management network. Use newly generated credentials for every deployment. The credentials in the test directories are public fixtures.
