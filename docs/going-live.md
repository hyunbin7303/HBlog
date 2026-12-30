# Going live

Run the commands in your own Terminal, in this order. They hide secrets while you paste them. Never put secrets in a file in this repository, a chat or a screenshot.

Expected cost: about $12 a month (Heroku Basic $7, database $5), plus a domain. Check the current prices before you confirm.

## 1. Stop the old server

The old code writes its secrets to the log when it starts. Stopping it first keeps the new secrets out of the log.

```zsh
heroku ps:scale web=0 -a hblog-web-api
```

## 2. Create the database

```zsh
heroku addons:create heroku-postgresql:essential-0 -a hblog-web-api --wait
heroku config -a hblog-web-api --json | grep -c '"DATABASE_URL"'    # should print 1
heroku pg:backups:schedule DATABASE_URL --at '03:00 America/New_York' -a hblog-web-api
```

## 3. Save the settings

Replace the R2 token first if its value was ever shared, then use the new keys here.

Replace `YOUR_ACCOUNT_ID` and `YOUR_BUCKET_ID` below. Both addresses are in the bucket's settings on Cloudflare: **S3 API**, without the bucket name at the end, and **Public Development URL**.

```zsh
app=hblog-web-api
code=$(openssl rand -hex 16)
read "id?R2 Access Key ID: "
read -s "key?R2 Secret Access Key: "; echo
heroku config:set -a $app \
  ASPNETCORE_ENVIRONMENT=Production \
  TOKEN_KEY=$(openssl rand -hex 64) \
  OAUTH_TICKET_SIGNING_KEY=$(openssl rand -hex 64) \
  Registration__SetupCode=$code \
  Media__ServiceUrl=https://YOUR_ACCOUNT_ID.us.r2.cloudflarestorage.com \
  Media__Bucket=hblog-media \
  Media__PublicBaseUrl=https://pub-YOUR_BUCKET_ID.r2.dev \
  Media__AccessKey=$id Media__SecretKey=$key > /dev/null && echo saved
heroku config:unset PROJECT_PATH -a $app > /dev/null
unset id key
```

Keep this window open: `$code` is needed in step 5.

## 4. Deploy

```zsh
git push origin develop
```

On GitHub, open a pull request from `develop` into `main`. Wait for the checks to pass, then merge it. Merging deploys to Heroku; follow it under **Actions**. When the deploy has finished, start the server:

```zsh
heroku ps:scale web=1:basic -a hblog-web-api
heroku logs --tail -a hblog-web-api    # wait for "Application started", then press Ctrl+C
```

Basic is the smallest size that does not go to sleep. A sleeping server would make everyone's website slow to open.

## 5. Create your account

In the window from step 3:

```zsh
open "$(heroku apps:info -a hblog-web-api --json | python3 -c 'import json,sys; print(json.load(sys.stdin)["app"]["web_url"])')admin/invite#$code"
```

Create your account and save the password in a password manager. This account is the administrator, and nobody else can reset its password. Then remove the code:

```zsh
heroku config:unset Registration__SetupCode -a hblog-web-api > /dev/null; unset code
```

Create a site, upload a photo, publish a post, and use **Website → Check the connection**.

## 6. Add a domain before inviting people

Photo addresses are saved inside posts, and people's websites contain the address of this server. Changing either later breaks them, so do this before anyone writes real posts or builds a website.

With a domain that is on Cloudflare, here `example.com`:

1. **Photos:** in the R2 bucket's settings, add the custom domain `media.example.com`. When it is active:
   ```zsh
   heroku config:set Media__PublicBaseUrl=https://media.example.com -a hblog-web-api
   ```
2. **This server:**
   ```zsh
   heroku domains:add api.example.com -a hblog-web-api
   heroku certs:auto:enable -a hblog-web-api
   ```
   In Cloudflare's DNS, add a `CNAME` record named `api` that points to the DNS target Heroku printed. Set it to **DNS only**: the limit on requests per visitor would otherwise count all visitors as one.
3. Delete the test posts and photos from step 5, and turn off the bucket's **Public Development URL**.
4. Open `https://api.example.com/admin` and invite people from there.

## If something goes wrong

* **The server does not start:** `heroku logs -n 200 -a hblog-web-api`. It stops on purpose when it cannot reach or update the database.
* **Uploads say photo storage is not set up:** one of the five `Media__` settings is missing.
* **The deploy step fails:** nothing has changed on the server yet. Fix it and run the job again.
