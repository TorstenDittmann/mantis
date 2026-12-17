# Mantis landing page

A static page with no build step. Images in `images/` are WebP copies of the screenshots in `docs/`.

```sh
python3 -m http.server 8080 --bind 127.0.0.1 --directory site
```

Deploy the `site/` directory to any static host, such as GitHub Pages.
