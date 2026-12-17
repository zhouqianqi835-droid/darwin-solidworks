# Connect this Git repository to GitHub

Git is already initialized on the original machine. **Connect GitHub.cmd** is a first-push helper for Windows with Git for Windows, Git Credential Manager and Node.js 18 or newer. You control when it opens a browser and when it sends commits.

1. Double-click **Connect GitHub.cmd** in the project folder. It lists committed files and history.
2. Sign in at [GitHub](https://github.com/new) in your browser. Create a **private** repository named `darwin-solidworks`. Leave the README, .gitignore and license options off so the repository is empty.
3. Paste its HTTPS URL in the helper. Check the account, repository name and visibility on GitHub. The helper cannot check privacy automatically. Type `PUSH` only when ready. Complete any sign-in requested by Git Credential Manager. Never paste a token or password into this helper or chat.
4. The helper refuses nonempty remotes and verifies that the remote main commit matches your local commit. It never force-pushes. If it stops after adding origin, rerun it for the same empty target.

**Privacy.** All commit history and commit author metadata travel with a push. Initial commits use the configured author name and a placeholder email. Later commits use your own Git configuration. You can set a [GitHub no-reply email](https://docs.github.com/en/account-and-profile/how-tos/email-preferences/setting-your-commit-email-address) in this repository before committing. Local files outside Git history stay on the machine. Always review diffs before staging.

For later updates use `git status`, `git diff`, `git add <file>`, `git commit -m "Describe the change"`, and `git push`. The [official GitHub setup guide](https://docs.github.com/en/migrations/importing-source-code/using-the-command-line-to-import-source-code/adding-locally-hosted-code-to-github) covers manual setup. No open-source license was selected for this project.
