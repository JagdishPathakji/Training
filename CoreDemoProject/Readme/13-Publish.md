# WHAT THIS FILE CONTAINS:
    Study about IIS and Publish

### 1. What does "Publishing" actually mean ?
- When you code in Visual Studio then run `dotnet run` or `F5`, you are running from source code in `Debug` mode.

- Publishing (`dotnet publish -c Release`) packages your app into a ready-to-run server folder.

It:
    Compiles all `.cs` files into optimized `Release .dll`(source .cs files are not included)

    Bundles all NuGet libraries 

    Copies `appsettings.json` and `appsettings.Production.json` and excludes `Properties/launchSettings.json`.

Two publish mode exists: 
    Framework dependent: small folder, server needs .NET 10 Runtime installed

    Self-contained: large folder, bunldes .NET 10 inside so the server needs nothing preinstalled

### 2. What changes in `Production` vs `Development` ?
Envrionment: 
    Development (from launchSettings.json)
    Production (default when launchSettings.json is absent)

Config Loaded:
    In Development from: appsettings.json + appsettings.Development.json + User Secrets (A hidden secrets.json file stored outside your project folder (%APPDATA%\Microsoft\UserSecrets\))

    In Production from: appsettings.json + appsettings.Production.json + Server Env Vars (Key-value variables stored in the Operating System)

Error Messages:
    In development we show: ex.Message
    In Production we hide internal details

Compilation:
    Debug (unoptimized)
    Release (optimized)

### 3. Whata is Kestrel ?
- In .NET Framework there is no built-in web-server. It had to sit inside IIS to receive HTTP request.

- In .NET 10, your app includes its own high-speed, cross-platform web server called Kestrel.

- When `app.Run()` runs, Kestrel is what opens port `7062`, reads raw HTTP bytes off the network, and sends them into your Controllers.

### 4. What is Reverse Proxy and why put one in front of Kestrel ?
A Reverse Proxy is a front-door server that sits between internet and kestrel:
    User Request -> HTTPS:443 -> Reverse Proxy (IIS) -> (HTTP: 5000) -> Kestrel (Our .NET APP)

A Forward Proxy hides the client. A Reverse Proxy sits in front of the server so the user only ever talks to the proxy, never directly to Kestrel.

### 5. Why not expose Kestrel directly ?
1. Multiple apps on 1 server: Only one program can listen on port 443. A Reverse Proxy owns 443 and routes api.example.com → Kestrel :5000, blog.example.com → Kestrel :5001. Port 443 is the default port for HTTPS (Hypertext Transfer Protocol Secure), which encrypts web traffic using SSL/TLS certificates. Whenever you visit a website starting with https://, your browser connects over port 443 to keep data private and verify the server's identity. 

2. HTTPS / SSL & Security: Manages SSL certificates (e.g., Let's Encrypt), blocks malformed traffic, and buffers slow clients so Kestrel stays free.

3. Crash / Reboot recovery: Kestrel is just a process; if it crashes or the server reboots, something outside it needs to restart it.

### 6. What is IIS ? (Windows Server)
IIS (Internet Information Service) is Microsoft's built-in web server for windows. When you host .NET 10 on windows server:
    - You install the .NET 10 hosting bundle on windows
    - dotnet publish automatically generates a `web.config` in `/publish`
    - IIS does both jobs at once:
        1. acts as the reverse proxy
        2. acts as the process manager (starts .dll, monitors it, restarts it if crashes)
    
### 7. What is Linux + Ngnix + `systemd` ?
On a Linux Server (like Ubuntu on AWS/Azure/DigitalOcean — cheaper, lighter, and standard for Docker/cloud), there is no IIS. So two tools split IIS's two jobs:

1. systemd (Process Manager — built into Linux)
    Runs dotnet CoreDemoProject.dll silently in the background on port 5000.
    Automatically starts it when Linux boots and restarts it if it ever crashes.

2. Nginx (Reverse Proxy — popular Linux web server)
    Listens publicly on ports 80/443 with your HTTPS certificate.
    Forwards incoming requests (proxy_pass http://localhost:5000) to Kestrel.

### 8. How Framework and Core are different and why to use Core ?
Framework: 
    Runs on Windows + IIS only
    Uses static helpers
    Needs third-party packages for DI, Swagger, Rate Limiting, Structured Logging
Core: 
    Cross platform (Windows, Linux, macOS, Docker) with built-in Kestrel
    Uses DI
    Built-in: DI, ILogger JSON scopes, Rate Limiting, Health Checks, Minimal APIs, OpenAPI

Use Core because:
- Run anywhere & cut hosting costs: Host cheaply on Linux/Docker instead of paying for Windows Server + IIS licenses.
- Way faster & leaner: Less memory, higher requests/sec, and zero-allocation tools (Utf8Json*, Source Generators).
- Future-proof: .NET Framework 4.8 is frozen for legacy maintenance; all new Microsoft and NuGet investments target .NET 8 / 10+.

### 9. Why .NET Framework was locked to windows ?
Deep Windows dependencies baked into its core: When Microsoft built .NET Framework in 2000–2002, it tied core libraries directly to Windows-only internals.

### 10. How .NET Core become cross platform ?
In 2014–2016, Microsoft rewrote the runtime (CoreCLR) and libraries from scratch to remove Windows-only assumptions:
    - Dropped System.Web + IIS lock-in: Built Kestrel on standard cross-platform OS sockets so it runs anywhere.
    - Also Core produces IL independent of hardware

### 11. Steps to publish
1. dotnet publish CoreDemoProject.csproj -c Release -o .\publish
    - Restores, compiles, and packages your app + NuGet .dlls + appsettings*.json into a server-ready folder.
    - -c Release (short for --configuration Release) → Compiles in Release mode (full compiler optimizations ON, debug checks OFF — faster than Debug).
    - -o ./publish (short for --output ./publish) → Writes the final bundle into ./publish right in your project directory instead of deep inside bin/Release/net10.0/publish/.
2. cd publish

3. 
- set ConnectionStrings__KnowledgeBase=Server=localhost;Port=3306;Database=knowledge_base;User Id=root;Password=root
- set Jwt__SecretKey=o9NFJVcx+nfIA32Pqhxo5E8u6jgUavsuX5nYiH1Ffvs=

4. dotnet CoreDemoProject.dll