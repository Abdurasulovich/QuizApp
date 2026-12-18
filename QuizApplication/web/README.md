# Quiz — web version

The same app as the Android one, for iPhone and computer users. It runs completely in the
browser: no server, no build step.

- Tests come from the same Google Drive folder as the mobile app (`js/config.js`).
  Add a `.docx` to the folder and it shows up for everyone the next time they open the site
  (or press ↻ on the home page).
- Results are saved in the browser of each user (IndexedDB) and shown under **Natijalar**.
- Works offline after the first visit, and can be added to the home screen:
  iPhone: Safari → Share → **Add to Home Screen**; Android: Chrome menu → **Install app**.

## Publish

The workflow `.github/workflows/deploy-web.yml` deploys this folder to GitHub Pages on every
push to `master` that changes it. One-time setup: repository **Settings → Pages → Source:
GitHub Actions**. The site is then at `https://<user>.github.io/<repo>/`.

## Run locally

Any static file server works, for example:

```
npx serve web
```

(Opening `index.html` directly from disk does not work, because browsers block ES modules on `file://`.)

## Question format (`.docx`)

```
Question text
=====
#Correct answer
=====
Wrong answer
=====
Wrong answer
+++++
Next question
...
```
