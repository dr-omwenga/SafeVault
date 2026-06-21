# SafeVault Frontend

This folder contains the frontend app separated from the backend API.

## Run frontend locally

Use any static server from this folder, for example:

```powershell
cd SafeVault-frontend
python -m http.server 5500
```

Open:

- http://127.0.0.1:5500

## Backend API

Run backend separately from the `SafeVault-backend` folder.

Default API base URL in UI:

- http://127.0.0.1:5139/api

If your backend runs on another URL, update the API base field in the page.
