## Railway Deployment

`HysBackend` can be deployed to Railway as the central panel/API. `MiniGuard.exe` stays on Windows PCs.

### Deploy backend

1. Create a new Railway project.
2. Point the service root to `HysBackend/`.
3. Deploy using the included [Dockerfile](c:/Users/Ege/Desktop/MiniGuard/HysBackend/Dockerfile).
4. Add a Railway volume so backend data persists across deploys.
5. After deploy, copy the public Railway URL.

The backend respects Railway's `PORT` variable and stores data under `RAILWAY_VOLUME_MOUNT_PATH` when present.

### Build agent installer for Railway backend

From the repo root:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Publish-Setup.ps1 -BackendUrl "https://your-service.up.railway.app"
```

This builds an agent-only installer. It does not bundle `HysBackend.exe`.

Installer output:

`artifacts\installer\MiniGuard-Setup.exe`

### Optional local mode

If you want the old all-in-one local backend installer:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\Publish-Setup.ps1 -IncludeBackend $true
```
