# Security policy

## Supported versions

Only the latest commit on the default branch gets security fixes.

## Reporting a vulnerability

Report vulnerabilities privately through GitHub. Open the **Security** tab and choose **Report a vulnerability**. Do not open a public issue.

Include the affected component, steps to reproduce and the impact you expect.

You should get a first reply within 7 days.

## Scope

In scope: authentication and authorization bypass, exposure of member data (NID, phone, email, address) that a privacy toggle should hide, payment and election integrity, injection, path traversal in uploads, and leaked secrets.

Out of scope: findings that need a rooted device or a compromised admin account, denial of service by volume, and issues in third-party services such as the payment gateway or email provider.

Do not test against a live deployment that holds real member data.
