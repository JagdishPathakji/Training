# WHAT THIS FILE CONTAINS:
    Environments in .NET Core

### 1. The Problem
You write one app, but it runs in several places:
    Your Laptop     We want local database, detailed errors, lots of logs
    Test Server     Test database, fake payment gateway
    Live Server     Real database, real payments, no error details shown to users

Without environments, you would edit the code or connection string before every deployment. If one day we forgot, and your test code would write to the live database.


### 2. What an environment is
An environment is just a name (a string) that tells the app where it is running, such as `Development` or `Production` or `Staging`. 
The name does nothing by itself, it is used in two ways:
    - To pick a settings files, such as `appsettings.Development.json`
    - To make decisions in code such as `if (app.Environment.IsDevelopment())`


### 3. How it works
When the app starts:
1. It reads the environment variable `ASPNETCORE_ENVIRONMENT`. (from `launchSettings.json`).
2. If nothing is set, it assumes `Production`.
3. It loads `appsettings.json`.
4. It loads `appsettings.{EnvironmentName}.json` on top of it.
5. Your code checks the name and switches features on or off.


### 4. Built-in types
- Development: Used for coding on your machine `IsDevelopment()`
- Staging: Final testing on a copy of live `IsStaging()`
- Production: Real users `IsProduction()`


### 5. The default
The default is `Production`. This is for safety. If someone forgets to configure a server, it won't expose error details. Currently we use `Development` Environment because of `launchSettings.json` present on our folder structure. This file is used only for local runs. It is not used on the server.


### 6. Overriding values
"Override" can mean two things:
A) Changing which environment is active
Step 1. Have these files in your project:
    appsettings.json
    appsettings.Development.json
    appsettings.Staging.json
    appsettings.Production.json

Step 2. Create one profile for each in Properties/launchSettings.json:
```json
{
  "profiles": {
    "Development": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:5000",
      "environmentVariables": { "ASPNETCORE_ENVIRONMENT": "Development" }
    },
    "Staging": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:5000",
      "environmentVariables": { "ASPNETCORE_ENVIRONMENT": "Staging" }
    },
    "Production": {
      "commandName": "Project",
      "applicationUrl": "http://localhost:5000",
      "environmentVariables": { "ASPNETCORE_ENVIRONMENT": "Production" }
    }
  }
}
```

Step 3. Pick one:
```bash
dotnet run --launch-profile Development
dotnet run --launch-profile Staging
dotnet run --launch-profile Production
```

- on a server. launchSettings.json isn't used there. Set the variable on the server itself, then start the published app.

B) Changing settings values
    `appsettings.json` is common to all:
    ```csharp
    {
        "AppName": "MyShop",
        "Logging": { "LogLevel": {"Default": "Warning"} },
        "Database": { "Server": "live-db", "Timeout": 30 }
    }
    ```

    `appsettings.Development.json` overrides the matching keys:
    ```csharp
    {
        "Logging": { "LogLevel": { "Default": "Debug" } },
        "Database": { "Server": "localhost" }
    }
    ```
It merges key by key. It does not replace the whole file. (Arrays merge by position, which can leave unexpected leftover items.)
    
The exact priority order for the values of settings is as follows:
1. appsettings.json
2. appsettings.{Environment}.json
3. User secrets (only in Development)
4. Environment variables
5. Command-line arguments


### 7. Some things in one environment but not another
- Put the key only in the file where you need it:
    `appsettings.json`
         { "EnableTestData": true }
    bool seed = builder.Configuration.GetValue<bool>("EnableTestData") // false elsewhere

- Use it
    `Services`:
    if (builder.Enviroment.IsDevelopment()) {
        builder.Services.AddScoped<IEmailSender, FakeEmailSender>();
    }
    else {
         builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
    }

    `Middlewares`:
    if (app.Environment.IsDevelopment())
    {
         app.UseSwagger();      // needs the Swashbuckle package
         app.UseSwaggerUI();
    }
    else  
    {
        app.UseExceptionHandler("/Error");
        app.UseHsts(); 
    }


### 8. Creating your own environment
It means inventing a new name, such as `QA`, and telling the app what to do for it. There is nothing to register.

Step1: Create `appsettings.QA.json`:
{
    "Database": { "Server": "qa-db" },
    "EnableTestData": true
}

Step2: Add a profile inside "profiles" in `launchSettings.json`:
"QA": {
  "commandName": "Project",
  "applicationUrl": "http://localhost:5001",
  "environmentVariables": { "ASPNETCORE_ENVIRONMENT": "QA" }
}

Step3: Check for it in `Program.cs`
if (app.Environment.IsEnvironment("QA"))
{
    app.MapGet("/qa-only", () => "Visible only in QA");
}

Step4: Run it
dotnet run --launch-profile QA