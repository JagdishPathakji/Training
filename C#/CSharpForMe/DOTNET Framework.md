# 1. Creating first .NET Framework Console Project
### 1.1 What is .NET Framework Console Application?
- A Console Application is a program that interacts with the user through a text-based console. It can read input, display output, perform calculations, access files, and connect to databases.
- A .NET Framework Console Application is a console program written in a language such as C# that uses the .NET Framework class libraries and runs on the .NET Framework runtime on Windows.
### 1.2 Complete Project Structure
- Suppose we create a Console App (.NET Framework) project named `FrameworkDemo` targeting .NET Framework 4.8. 
- A typical project structure looks like this:
	![[Pasted image 20261010145025.png]]
### 1.3 Meaning, work and need of each file
- `FrameworkDemo.sln` - Solution file
	- Meaning: A solution is a container that organizes one or more related project in Visual Studio.
	- What it does:
		- Records which project belong to the solution.
		- Stores solution-level configurations, such as Debug and Release.
		- Helps visual studio coordinate builds across multiple projects.
	- Why it is needed:
		- Image a `Knowledge Base` system with separate projects for a console application, a class library and tests. The solution groups them so you can open and manage them together.
		- A solution file does not contain your application's business logic, and it is not an executable program.
		- A solution can contain multiple projects, and a project can generally be opened separately without its solution file.
- `FrameworkDemo.csproj` - Project file
	- Meaning: The `.csproj` file defines how the C# project is built.
	- It can specify:
		- The target framework.
		- Which source files and resources belong to the project.
		- The output type, such as an executable.
		- Compiler settings, constants and warning behavior.
		- Build configurations and output paths.
		- NuGet package integration and other build targets.
		- References to framework assemblies and other libraries.
	- Why it is needed: The compiler and build system need instructions about what to compile, which libraries to reference and what output to produce.
- `Program.cs` - Source code file
	- Meaning: A `.cs` file contains C# source code.
		- It can contain classes, interfaces, structs, enums, methods, namespaces and other C# declarations.
		- In a traditional Console Application, `Program.cs` commonly contains the `Main()` method.
	- Why it is needed: This is where you write the program's logic. You can create additional files such as `Student.cs`, `Database.cs` and `FileHelper.cs` to separate responsibilities. The filename `Program.cs` is a convention, not a requirement. You could place the entry point in another `.cs` file, provided the project has a valid entry point.
- `Properties/AssemblyInfo.cs` - Assembly metadata
	- Meaning: This files defines metadata about the compiled assembly using assembly level attributes.
	- What it does: 
		- Defines descriptive information about the assembly.
		- Specifies assembly version information.
	- Why it is needed: 
		- Tools, installers and applications can inspect assembly metadata to identify the compiled output.
- `App.config` - Application configuration
	- Meaning: An XML configuration file for settings that the applications or its libraries may read at runtime.
	- `App.config` is optional.
- `References` - External and framework libraries
	- Meaning: `References` is a virtual folder shown in Visual Studio's Solution Explorer. It represents assemblies and libraries that the project can use.
	- Why it is needed: Your application rarely implements every capability itself. References allow it to use the .NET Framework class libraries and third-party assemblies.
- `bin/` - Build output folder
	- Meaning: The `bin` folder normally contains the compiled application and its output dependencies.
	- Debug: A build configuration commonly used during development. It includes debugging symbols and disables some optimizations.
	- Release: A build configuration commonly used for deployment and performance testing. It usually enables compiler optimizations.
	- Why it is needed: The compiled output is what you run or deploy. For a typical console application, the `.exe` is the executable, while its required DLLs and configuration files support execution.
- `obj/` - Intermediate build files
	- Meaning: The `obj` directory holds intermediate files created during compilation and building.
	- Why it is needed: The build system uses these files to organize compilation and avoid repeating work unnecessarily.
- How the files work together
	![[Pasted image 20261010150623.png]]

# 2. Debugging in Visual Studio
### 2.1 What is debugging ?
- Debugging is the process of finding, understanding, and fixing errors in a program by examining its execution and internal state.
- When we write a program, three types of errors can occur:
	- 1. Compile-time error:- Code violates language or compilation rules.
	- 2. Runtime error:- An error occurs while the program is executing.
	- 3. Logical error:- The program executes but produces an incorrect results.
- Debugging tools are especially useful for runtime and logical errors. Compile-time errors are usually identified by the compiler before execution.
### 2.2 Why do we need a debugger ?
- Consider this program:
```csharp
using System;

namespace FrameworkDemo {
	
	internal class Program {
		
		static void Main(string[] args) {
			
			int price = 1000;
			int discount = 20;
			
			int finalPrice = price - discount / 100;
			Console.WriteLine(finalPrice);
		}
	}
}
```
- Here, we intended to calculate a 20% discount on a price of 1000. However the program prints 1000, not 800. 
- The program compiles and executes without throwing an exception. The problem is the calculation:
```csharp
int finalPrice = price - discount / 100;
```
- Integer division gives `20 / 100 = 0`, so the result is `1000 - 0 = 1000`.
- The correct expression is:
```csharp
int finalPrice = price - (price * discount / 100);
```
- This is a logical error. A debugger lets you inspect the value of `price, discount and finalPrice` while the program executes, helping us identify where the calculation goes wrong.
### 2.3 What is breakpoint ?
- A breakpoint is a marker we place on a line of code to tell the debugger to pause program execution when that line is about to execute. 
- Without a breakpoint, the program generally execute continuously until it finishes or encounters an error. With a breakpoint, we can stop at a specific point and investigate what the program is doing.
- For example:
```csharp
int price = 1000;
int discount = 20;
int finalPrice = price - discount / 100;

Console.WriteLine(finalPrice);
```
- Suppose we want to investigate why `finalPrice` is incorrect, we can place a breakpoint on the `formula line`.
- When the execution reaches that line, Visual Studio pauses before executing it. We can then inspect `price` and `discount` to understand the calculation.
- A breakpoint does not fix the code or change its logic. It only controls where execution pauses.
### 2.4 Practical exercise: Create our first breakpoint
- Use the existing `FrameworkDemo` .NET framework 4.8 Console Application.
- Use the same `price, discount` code.
- Shortcut commands inside visual studio for debugging:
	- ctrl + F5 to run the program without debugging
	- F5 to run the program with debugging
	- F5 to continue the execution after a breakpoint
	- Shift + F5 to stop the debugging
	- Ctrl + Shift + F5 to restart the debugging
- We have to first place the breakpoint by clicking on the left margin of line number for which we want to breakpoint.
	![[Pasted image 20261010180600.png]]
- The red circle indicates that a breakpoint has been set. It does not mean an error exists on that line.
- Execution is paused before the line is executed.
- We can inspect values of all the variables.
- A breakpoint pauses before the marked statement executes. Therefore, when you stop on an assignment, the assigned value has not yet been updated by that statement.
- A breakpoint only works when the debugger is attached. Running with `Ctrl + F5` does not normally stop at your debugger breakpoints.
- A red breakpoint does not indicate a bug. It is simply a debugging instruction.
- Execution may not stop if a breakpoint cannot be bound to executable code. For example, the line may not produce an executable instruction, or the relevant code may not be loaded.
- A breakpoint can be enabled or disabled. A disabled breakpoint remains configured but does not pause execution.
### 2.5 What is stepping through the code ?
- Previously we have learned how to use a breakpoint to pause program execution.
- Once execution is paused, we often need to understand what happens next, which method gets called, and how variable values changes.
- Stepping through code means executing a program in controlled increments using Visual Studio debugger. 
- Visual studio provides three important commands:
	- Step Over (F10): Execute the current statement without stepping into a called method.
	- Step Into (F11): Enter a method called by the current statement.
	- Step Out (Shift + F11): Finish executing the current method and return to its caller.
- These commands helps us understand the program's execution flow without adding breakpoints to every line.
### 2.6 Understand the difference
```csharp
static void Main(string[] args)
{
    int price = 1000;
    int discount = 20;

    int discountAmount = CalculateDiscount(price, discount);

    int finalPrice = price - discountAmount;

    Console.WriteLine(finalPrice);
}

static int CalculateDiscount(int price, int discount)
{
    int amount = price * discount / 100;
    return amount;
}
```
- Suppose execution is paused at this statement:
```csharp
int discountAmount = CalculateDiscount(price, discount);
```
![[Pasted image 20261010181838.png]]
### 2.7 When should we use each command ?
![[Pasted image 20261010182039.png]]
Note: With a breakpoint on the first line, pressing F10 executes one statement at a time.
### 2.8 Autos and Locals Windows
- The goal of this concept is to learn how to inspect variable values while our .NET Framework application paused in the debugger, without adding `Console.WriteLine()` statements.
- We could print every variable using `Console.WriteLine()`, but that requires modifying our code. Visual Studio provides debugging windows to inspect values directly while execution is paused.
- Autos and Locals are two debugging windows that help you inspect variables without changing your source code.
#### 2.8.1 Autos window
- The Autos window displays variables and expressions that are relevant to current statement and nearby statements.
- For example:
```csharp
int price = 1000;
int discount = 200;
int finalPrice = price - discount; // Breakpoint here
Console.WriteLine(finalPrice);
```
- When execution pauses at the breakpoint, the Autos window may show variables relevant to this line, including `price`, `discount`, and potentially `finalPrice`, depending on their scope and relevance.
- Important: Autos does not necessarily display every variable in the method. It focuses on variables associated with the current execution location.
- While execution is paused: Open Debug -> Windows -> Autos
#### 2.8.2 Locals window
- The Locals window displays local variables and parameters available in the current function's scope. 
- consider:
```csharp
static void CalculatePrice()
{
    int price = 1000;
    int discount = 200;
    int finalPrice = price - discount; // Breakpoint here

    Console.WriteLine(finalPrice);
}
```
- When execution pauses inside CalculatePrice(), the Locals window can show:
![[Pasted image 20261010192332.png]]
- When execution is paused: Open Debug -> Windows -> Locals
### 2.9 Watch window
- The `Watch window` lets us manually select variables and expressions to monitor while program is paused during debugging.
- We have learned Autos and Locals, which display variables automatically. Watch is different because `we decide what to monitor`.
- Suppose we're debugging a larger program and want to monitor:
	- price
	- discount
	- price - discount
	- finalPrice
- Autos might show relevant variables, and Locals shows local variables in scope. But if we specially want to monitor an expression such as `price - discount`, the Watch window lets us add it explicitly.
- We can keep these expressions visible while stepping through the program.
- While execution is paused: Open Debug -> Windows -> Watch -> WatchNo -> Enter variables / expressions
### 2.10 Call Stack Window
- The `Call Stack` shows the chain of function calls that led to the current execution point.
- Suppose function `A() calls B() calls C()`. If execution pauses inside `C()`, the Call Stack shows how the program reached `C()`.
- This chain is called the `Call Stack` because each active function call has a stack frame containing information about the call, such as its local execution context and where it should return.
- It is particularly useful when a bug occurs deep inside a function and you need to find out which part of your application called it.
- While execution is paused: Open Debug -> Windows -> Call Stack
### 2.11 Conditional breakpoints
- A conditional breakpoint pauses program execution only when a specified condition becomes true.
- A normal breakpoint pauses every time execution reaches its line. A conditional breakpoint adds a condition, allowing you to focus on a particular situation without repeatedly stopping the program.
#### 2.11.1 Why do we need conditional breakpoints ?
- Suppose you are processing 1000 products in a loop, but bug occurs only when a product has a negative price.
- With an ordinary breakpoint, Visual Studio pauses on every iteration. You would have to keep pressing F5 until the problematic product articles.
- With a conditional breakpoint, you can tell Visual Studio to pause only when price < 0.
### 2.12 Editing Code while Debugging (Edit & Continue)
- Edit and Continue allows us to modify supported parts of your C# code while the program is paused in the debugger, then continue without restarting the application. 
- It is useful when you discover a mistake during debugging and want to test a correction immediately.
#### 2.12.1 Why do we need it ?
- Suppose your code calculates discount incorrectly:
```csharp
int price = 2000;
int discount = price * 10 / 1000; // incorrect formula
```
- You intended to calculate a 10% discount, so the divisor should be 100, not 1000.
- Without Edit and Continue, your usual workflow is:
	- stop debugging
	- modify the code
	- rebuild and run the application again
	- reproduce the debugging situation
- With Edit and Continue, you can correct supported code while execution is paused and continue the current debugging session.
#### 2.12.2 Limtations
- The project must be running under the debugger.
- Some changes may be rejected and require stopping and rebuilding.
- Changes to method signatures, class structure, or certain generic declarations may not be supported in the current session.
#### 2.12.3 When does Visual Studio reject an edit ?
![[Pasted image 20261011002108.png]]
- Edit and Continue internal in one line: `This process is commonly described as applying a delta: an update to parts of the loaded program rather than recompiling and restarting the entire application.`
- For your .NET Framework 4.8 learning, remember this rule: method-body edits are generally easier to apply; changes to type structure, method signatures, or the active execution point are more likely to require a restart.
### 2.13 Data Inspection
- Data inspection means examining the actual runtime values of variables while your program is executing under the debugger.
- Suppose your code contains:
```csharp
Product product = new Product {
	Id = 101,
	Name = "Laptop",
	Price = 50000
};
```
- You want to inspect:
	- product.Id
	- product.Name
	- product.Price
	- The entire product object
	- A particular element in an array of products
- You could print every value using `Console.WriteLine()`, but that requires modifying your code. Visual Studio lets you inspect values directly.
- Autos, Locals, and Watch are windows for inspecting data. DataTips and debugger visualizers provide additional ways to inspect it.
#### 2.13.1 DataTips: inspect values by hovering
- A DataTip is a smaller debugger popup that appears when you hover over a variable or expression while execution is paused.
- For example:
```csharp
int price = 50000;
int discount = 5000;
int finalPrice = price - discount; // Set breakpoint here
```
- When the debugger pauses, hover over `price`.
- Visual Studio can display its current value, without requiring you to open another window.
- You can also hover `finalPrice` after its assignment has executed.
#### 2.13.2 Debugger Visualizer
- A debugger visualizer is a specialized view that helps you inspect a value in a more readable or useful format than the ordinary debugger display.
- For example, suppose a string contains a large JSON document:
```csharp
string json = "{\"name\":\"Laptop\",\"price\":50000}";
```
- The ordinary DataTip shows the string's value. A suitable visualizer can display structured data in a more convenient view.
- Visual Studio provides built-in visualizers for certain types, and additional visualizers may be available through extensions.
- Object expansion lets you browse an object's fields and properties. A visualizer presents supported data using a specialized view. Not every type has a visualizer.
### 2.14 Conditional Compilation
#### 2.14.1 What is conditional compilation ?
- Conditional compilation allows the C# compiler to include or exclude parts of source code based on compilation symbols.
- For example, you might want diagnostic messages during development but exclude them from a production build.
```csharp
#if DEBUG
	Console.WriteLine("Debugging information");
#endif
```
- When the `DEBUG` symbol is defined, the compiler includes the statement. When it is not defined, the statement is excluded from the compiled output.
- This is different from a normal `if` statement.
```csharp
if(isDebugMode)
{
    Console.WriteLine("Debugging information");
}
```
- A normal `if` is a runtime decision: the program executes and evaluates the condition. 
- `#if` us a compile-time decision: the compiler determines which source-code sections to compile.
#### 2.14.2 How `#if` works
- The basic syntax is:
```csharp
#if SYMBOL_NAME
    // code included when SYMBOL_NAME is defined
#endif
```
- `#if` starts the conditional section.
- `SYMBOL_NAME` is a compilation symbol.
- `#endif` ends the section.
- if the symbol is not defined, the code between them is excluded.
- A compilation symbol is a name that the compiler recognizes as either defined or undefined. It is not a variable and does not hold a runtime value.
#### 2.14.3 Compilation Symbols
The three symbols `DEBUG`, `RELEASE`, and `TRACE` are used for conditional compilation, but they serve different purposes. One important correction: `DEBUG` and `TRACE` are common predefined project symbols; `RELEASE` is a convention you can define yourself.

![[Pasted image 20261011181837.png]]

##### `DEBUG` — development and troubleshooting
Use it for code that helps you investigate problems during development but should generally be excluded from production builds.

```csharp
#if DEBUG
Console.WriteLine("Inspecting login variables...");
#endif
```

Debug configuration is intended for development and troubleshooting. It commonly enables the `DEBUG` symbol and uses debugging-friendly compiler settings.

Example: You are investigating why login validation fails. You temporarily print internal diagnostic information in Debug builds.
##### `TRACE` — diagnostics across environments
Use it for diagnostic instrumentation that you may want in both Debug and Release builds.

```csharp
#if TRACE
System.Diagnostics.Trace.WriteLine("Login process started.");
#endif
```
Example: You want to record when a login process starts or an important operation fails, including in a deployed application.

Important: defining `TRACE` only controls whether the code is compiled. It does not automatically save logs to a file or send them to a logging service. You must configure an appropriate listener or logging destination.

##### `RELEASE` — Release-specific code
Use this only if you have a genuine reason to compile certain code exclusively into Release builds.

```csharp
#if RELEASE
Console.WriteLine("Release build identifier.");
#endif
```
Example: You want a build-specific informational message or a diagnostic marker included only in Release builds.

Visual Studio does not necessarily define `RELEASE` automatically. You must add it to the Release configuration's conditional compilation symbols if you intend to use it.

Release configuration is intended for distributing or deploying the application. It commonly excludes the `DEBUG` symbol and enables compiler optimizations.
### 2.15 Debug vs Release
Debug and Release are build configurations. They tell the compiler how to build your application for different purposes.
- Debug: optimized for development, testing, and troubleshooting.
- Release: optimized for deployment and production use.

![[Pasted image 20261011183221.png]]
#### 2.15.1 What optimizations are made in Release builds ?
1. computes constant expressions at compile time (a = 10 * 10).
2. replaces variables whose values are known with those values where possible.
3. generates more efficient machine instructions and arranges code to improve execution.
4. replaces some method calls with the method's body to reduce call overhead.

# 3. Security in .NET 
### 3.1 What is application security ?
- Application security is the practice of protecting software, its data, and its operations against unauthorized access, misuse, modification, disclosure, and disruption.
- Consider a Knowledge Base application with these APIs:
```bash
GET    /api/articles
GET    /api/articles/101
POST   /api/articles
PUT    /api/articles/101
DELETE /api/articles/101
GET    /api/users/25
```
- Each API performs an operation on a resource. Security determines which requests should be allowed and which should be rejected.
- For example:
	- Anyone might be allowed to read published articles.
	- An authenticated author might be allowed to create articles.
	- Only the article's author or an editor might be allowed to edit it.
	- Only an administrator might be allowed to delete users.
- The key idea is that an `API` being reachable does not mean every caller should be allowed to perform every operation.
### 3.2 What are we protecting ?
![[Pasted image 20261011191921.png]]
### 3.3 The three fundamental security goals: CIA traid
1. Confidentiality:
- Only authorized parties can access information.
- Example: *User A must not be able to read User B's private drafts simply by change /api/users/10 to /api/users/11.*

2. Integrity:
- Data and operations must be protected against unauthorized and unintended changes.
- Example: *A normal author must not be able to change an article's status to Published if only an editor can publish it.*

3. Availability:
- Authorized users should be able to access the service when they need it.
- Example: *An attacker floods an article API with requests, exhausting its database connections and preventing normal users from retrieving articles.*
### 3.4 Never trust the client
1. Identify the caller using a trusted server-side authentication mechanism.
2. Load the article from the database.
3. Verify that the caller is allowed to edit that article.
4. Accept only fields that the caller is permitted to modify.
5. Apply separate authorization rules for publishing.
6. Save the validated changes
### 3.5 Security principles we should use
1. Least privilege:
	- Give each user, process and service only the permissions needed to perform its tasks.
2. Defense in depth:
	- HTTPS to protect traffic in transit. (unauthorized parties cannot read, steal or alter data)
	- Authentication to establish identity.
	- Authorization to enforce permissions.
	- Input validation to reject invalid data.
	- Database permissions to limit damage.
	- Rate limiting and monitoring to detect or reduce abuse.
3. Minimize exposed information
### 3.6 Transport security and data security
**HTTPS** protects data in transit. It helps protect traffic against interception and tampering while it travels between a client and server. It does not, by itself, decide whether the caller may read an article.

**Encryption** at rest protects stored data. Encryption is designed to be reversible with the appropriate key. 

Password hashing is designed to verify passwords without storing the original password. Passwords should be stored using an appropriate password-hashing algorithm, not reversible encryption or a plain fast hash such as SHA-256 alone.
### 3.7 Cross-Origin Resource Sharing
#### 3.7.1 What is an origin ?
- An origin is the combination of three things:
	- Scheme: `http` or `https`
	- Host: the domain name or IP address
	- Port: the network port used by the server
- Two URLs have the same origin only when all three match. Path does not affect origin.
- Consider these URLs for frontend:
![[Pasted image 20261011193805.png]]
#### 3.7.2 What do CORS do ?
- CORS acts an as controlled gatekeeper that lets server explicitly tell the browser who is allowed to access their data.
- By default, browsers block JavaScript from reading data across different origins.
- CORS provides a mechanism for a server to say "*Hey browser, I know this request is coming from another origin, but i trust them. Let them read the data.*"
#### 3.7.3 Why do browsers implement CORS ?
- The problem:
	- Browsers automatically attach your cookies (may contain login information) to every request sent to a website (even if the request was triggered by a script on a completely different site). This can be harmful 
- The solution:
	- Browsers implement CORS to prevent malicious websites from abusing this automatic cookie feature. Without CORS, any random website could use your active browser sessions to steal your emails, read your bank statements, or delete your accounts.
#### 3.7.4 What happens when origins are same ?
- When the origins are exactly same, CORS does not apply at all, and the request is permitted instantly. This is governed by the `Same-Origin Policy (SOP)`.
#### 3.7.5 What is the `Same-Origin Policy (SOP) ?`
- Need: A browser needs a rule to that prevents a website from freely reading private data returned by another website where the user may already be logged in.
- The `Same-Origin Policy` is a browser security mechanism that restricts how a document or script loaded from one origin can interact with resources from another origin. CORS provides a controlled way for a server to relax this restriction for certain cross-origin requests.
#### 3.7.6 What is the `Origin` request header ?
- Need: When an API receives a cross-origin browser request, it needs information about the requesting page's origin so it can decide whether to permit that origin to read the response.
- Any website that crosses over a different origin, the browser automatically adds an `Origin` request header.
- Example:
```bash
GET /api/articles HTTP/1.1
Host: localhost:5000
Origin: http://localhost:3000
```
- Understand each part:
	- `GET` — the HTTP method.
	- `/api/articles` — the requested API resource.
	- `Host: localhost:5000` — the server being contacted.
	- `Origin: http://localhost:3000` — the origin from which the browser request was initiated.
- The `Origin` header contains the scheme, host, and port. It does not include the page's path.
- The browser supplies this header for applicable requests; frontend code generally does not need to add it manually. In fact, JavaScript cannot freely set the `Origin` header itself.
#### 3.7.7 What is `Access-Control-Allow-Origin` ?
- Need: The browser needs a response from the API indicating whether the request origin is allowed to read the response.
- The API can provide this information through the `Access-Control-Allow-Origin` response header.
- Suppose the request contains:
```bash
Origin: http://localhost:3000
```
- The API can respond:
```bash
HTTP/1.1 200 OK
Content-Type: application/json
Access-Control-Allow-Origin: http://localhost:3000
```
- The browser sees that the API permits `http://localhost:3000` and can make the response available to JavaScript.
#### 3.7.8 The Basic CORS flow
![[Pasted image 20261011204446.png]]
#### 3.7.9 Simple vs preflight requests
- Question: *When your frontend calls an API on a different origin, does the browser send the actual request immediately, or does it check permission first?*
- There are two possibilities.

***Case 1: Simple request - actual request goes first.***
- Suppose your frontend runs at `http://localhost:3000` and your API runs at `http://localhost:5000`.
- Your frontend executes:
```js
fetch("http://localhost:5000/api/articles");
```
- The browser sends the actual GET request immediately.
- If the API does not provide the required CORS permission, the browser blocks JavaScript from reading the response. The request may already have been processed by the API.

***Case 2: Preflight request - permission check goes first***
- Now suppose frontend wants to update an article using `PUT`:
```js
fetch("http://localhost:5000/api/articles/10", {
    method: "PUT",
    headers: {
        "Content-Type": "application/json"
    },
    body: JSON.stringify({ title: "Updated article" })
});
```
- The browser sees that this request requires a preflight check. Before sending the actual `PUT`, it sends an `OPTIONS` request asking whether the operation is permitted.
- The `OPTIONS` request is a permission check. It is not the request that updates the article.
- ![[Pasted image 20261011230405.png]]
##### 3.7.9.1 When simple and when preflight request happen ?
- A cross-origin browser request generally avoids preflight only when it satisfies all CORS-safelisted request conditions.
- ![[Pasted image 20261011230646.png]]
- ![[Pasted image 20261011230710.png]]
#### 3.7.10 Important CORS Header
- Need: The browser and API need a way to communicate which origins, methods, and headers are permitted. These HTTP header carry that information.
- Headers used in preflight request![[Pasted image 20261011231136.png]]
- Example:
```bash
OPTIONS /api/articles/10 HTTP/1.1
Origin: http://localhost:3000
Access-Control-Request-Method: PUT
Access-Control-Request-Headers: content-type, authorization
```
- The browser is asking whether it can send a `PUT` request from this origin with the `Content-Type` and `Authorization` headers.
- Headers used in the response
- ![[Pasted image 20261011231240.png]]
- Example: preflight response
- The API receives the preflight request shown above and responds:
```bash
HTTP/1.1 204 No Content
Access-Control-Allow-Origin: http://localhost:3000
Access-Control-Allow-Methods: PUT
Access-Control-Allow-Headers: Content-Type, Authorization
Access-Control-Max-Age: 600
```
- This indicates that the origin, method, and requested headers are permitted. The browser can cache the preflight result for up to 600 seconds, subject to browser limits and other cache rules.
##### 3.7.10.1 Important Headers to Learn
1. Origin
- The server needs to know which origin initiated a cross-origin browser request so it can apply its CORS policy.
- The browser sends this request header with the requesting page's origin, consisting of the scheme, host, and port. For example, `Origin: http://localhost:3000` identifies the frontend origin. It does not prove the caller's identity or grant permission by itself.
2. Access-Control-Allow-Origin
- The browser needs to know which origin the server permits to read the response.
- The server sends this response header to grant CORS access to a specific origin, such as `Access-Control-Allow-Origin: http://localhost:3000`. The wildcard `*` permits any origin under non-credentialed CORS rules. It cannot be used to authorize credentialed CORS responses.
3. Access-Control-Allow-Methods
- During preflight, the browser needs to determine whether the intended HTTP method is permitted.
- The server sends this response header to list permitted methods, such as `Access-Control-Allow-Methods: GET, POST, PUT`. The browser checks that the intended method is allowed before sending the actual preflighted request. 
4. Access-Control-Allow-Headers
- The browser needs to determine whether it may send the intended non-safelisted request headers.
- The server lists permitted request headers in this response header, for example, `Access-Control-Allow-Headers: Content-Type, Authorization`. During preflight, the browser checks whether the headers requested through `Access-Control-Request-Headers` are permitted.
5. Access-Control-Expose-Headers
- Frontend JavaScript cannot read every response header by default, even when the CORS request succeeds.
- The server uses this response header to expose additional response headers to JavaScript, such as `Access-Control-Expose-Headers: X-Total-Count`. The frontend can then read that header through `response.headers.get("X-Total-Count")`. It does not control which request headers the browser may send.
6. Access-Control-Allow-Credentials
- The server allows the browser to give the API's response to frontend JavaScript when the request uses credentials, such as login cookies.
- ![[Pasted image 20261011232505.png]]
- `credentials: "include"` → The browser can send applicable login cookies with the request.
- `Access-Control-Allow-Credentials: true` → The browser is allowed to give the response to frontend JavaScript when credentials are used.
7. Access-Control-Max-Age
- Repeating the same preflight permission check for every request can add unnecessary network latency.
- The server uses this response header to specify how long the browser may cache a successful preflight result, in seconds. For example, `Access-Control-Max-Age: 600` requests caching for 10 minutes, subject to browser-imposed limits. Caching this permission avoids repeated preflight requests while the cached result remains valid.
##### 3.7.10.2 What is credentialised CORS request and response ?
A credentialed CORS response means the response to a cross-origin request that uses credentials, such as login cookies.

Example:
1. You log in to a website, and the browser stores a login cookie.
2. Your frontend at `http://localhost:3000` requests your profile from `http://localhost:5000`.
3. The frontend uses `credentials: "include"` so the browser can send the applicable login cookie.
4. The API returns your profile.

This is a credentialed CORS request and its response is a credentialed CORS response.
#### 3.7.11 Credentials and Cookies in CORS
- Need: sometimes a frontend needs to call an API using the user's login session. Credentialed CORS controls whether the browser can send credentials and allow frontend to read the response.

(1) Non-credentialed CORS
- Suppose your frontend requests public articles:
```js
fetch("http://localhost:5000/api/articles");
```
- By default, it does not send cookies to a different origin.
- The API can respond:
```
Access-Control-Allow-Origin: *
```
(2) Credentialed CORS
- Suppose the user is logged in, and the API uses a cookie to identify their session. The frontend requests their private profile:
```js
fetch("http://localhost:5000/api/profile", {
    credentials: "include"
});
```
- `credentials: "include"` tells the browser to include applicable credentials, such as cookies, in the cross-origin request. 
- The API responds:
```
Access-Control-Allow-Origin: http://localhost:3000
Access-Control-Allow-Credentials: true
```
##### 3.7.11.1 What does `Access-Control-Allow-Credentials` do?
- It tells the browser whether it may give frontend JavaScript the response to a credentialed CORS request.
- `true`: Allows this, provided the other CORS requirements pass.
- Header missing: The browser does not allow JavaScript to read a credentialed CORS response.
- `false`: Not a valid value for this header; omit the header if credentialed CORS is not allowed.
##### 3.7.11.2 There are 4 main combinations to understand
![[Pasted image 20261011233728.png]]
### 3.8 Authentication
#### 3.8.1 Cookies 
- (1) What exactly is a cookie ?
	- A cookie is a small piece of data that a server asks a browser to store and send back with later HTTP requests.
	- For example, a server sends this response:
		```bash
		HTTP/1.1 200 OK
		Set-Cookie: theme=dark; Path=/
		Content-Type: application/json
		
		{"message": "Preference saved"}
		```
	- The browser stores the cookie:
		- Name = theme
		- Value = dark
		- Path = /
	- When the browser makes another requests to that server, it automatically send:
		```bash
		GET /api/articles HTTP/1.1
		Cookie: theme=dark
		```
	- The server can now read the preference without asking the user to send it manually in every request.
	- Cookies let browsers preserve information across otherwise independent HTTP requests. That is useful for preferences, shopping carts, sessions, and authentication.
	- A cookie is not inherently an authentication mechanism. 

- (2) The Complete cookie lifecycle
	- Browser sends a request
	- Server processes the requests
	- Server sends Set-Cookie
	- Browser stores the cookie
	- Browser sends it on eligible requests
	- Server reads and validates it

- `Set-Cookie`: server to browser.
- `Cookie`: browser to server.

- (3) Understanding `Set-Cookie` properly
```bash
Set-Cookie: sessionId=abc123; Path=/; Max-Age=1800; Secure; HttpOnly; SameSite=Lax
```
	- sessionId=abc123 - cookie name and value
	- Path=/ - cookie applies to paths under / 
	- Max-Age=1800 - browser cookie lifetime is 1800sec
	- Secure - browser sends the cookie only over HTTPS
	- HttpOnly - Javascript cannot access it through document.cookie
	- SameSite=Lax - Allows cookies in same-site context and certain cross-site top-level navigations, commonly with safe methods such as `GET`
	- SameSite=None - Allows cross-site cookie use
	- SameSite=Strict - Restricts cookies to same-site contexts

- (4) Sample Code for Response Cookie
```csharp
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Web.Http;

public class PreferencesController : ApiController
{
    [HttpPost]
    [Route("api/preferences")]
    public HttpResponseMessage SavePreference()
    {
        var response = Request.CreateResponse(
            HttpStatusCode.OK,
            new { Message = "Preference saved" }
        );

        var cookie = new CookieHeaderValue("theme", "dark")
        {
            Path = "/",
            HttpOnly = true,
            Secure = true,
            MaxAge = TimeSpan.FromHours(1)
        };

        response.Headers.AddCookies(new[] { cookie });

        return response;
    }
}
```

- (5) Sample Code for Reading Request Cookies
```csharp
using System.Linq;
using System.Web.Http;

public class PreferencesController : ApiController
{
    [HttpGet]
    [Route("api/preferences")]
    public IHttpActionResult GetPreference()
    {
        var cookie = Request.Headers
            .GetCookies("theme")
            .FirstOrDefault()?
            .Cookies
            .FirstOrDefault();

        string theme = cookie?.Value;

        return Ok(new
        {
            Theme = theme ?? "default"
        });
    }
}
```
#### 3.8.2 Session
- (1) What is a session ?
	- A session is server-side state associated with a client across multiple HTTP requests.
	- Suppose a user visits your Knowledge Base application and adds articles to a temporary reading list. You want the server to remember that list across requests without requiring the user to send the entire list each time.
	- A session lets the server store that information and associate it with subsequent requests from the same client.
		Request 1: User visits the API
		    ↓
		Server creates or identifies a session
		    ↓
		Server stores data associated with that session
		    ↓
		Browser receives a session identifier
		    ↓
		Request 2: Browser sends the session identifier
		    ↓
		Server retrieves the associated session data

- (2) How does a session work ?
	- Imagine the server maintains this session data:
		- session ID      User ID       Reading list
		- S-A81X          42                Article 10, Article 15
	- The browser does not need to carry the reading list. It only needs to send the session identifier associated with its session.
	- For example, the server may issue:
		```bash
		HTTP/1.1 200 OK
		Set-Cookie: SessionId=S-A81X; Path=/; HttpOnly; Secure
		```
	- On a later request, the browser sends:
		```
		GET /api/reading-list HTTP/1.1
		Cookie: SessionId=S-A81X
		```
	- The server uses that identifier to find the associated state and retrieve the reading list.

- (3) How does the server store session data ?
	- ASP.NET Framework supports multiple session-state storage modes.
	- ![[Pasted image 20261013004205.png]]
- (4) Session expiration and lifecycle
	- A session is not necessarily permanent. ASP.NET Framework's session-state configuration includes a timeout, commonly 20 minutes by default.
	- The timeout is measured in minutes of inactivity under the ASP.NET session-state model.
	- Understand three separate lifetimes:
		1. Browser cookie lifetime: How long the browser retains the session identifier.
		2. Server session lifetime: How long the server retains the associated session data.
		3. Authentication lifetime: How long the user's authentication remains valid.
	- A session-based logout should invalidate the server-side session or remove its authentication state. The browser's session cookie should also be expired where appropriate.
- (5) Overall Idea
	- Cookie: Data is stored in the browser and sent to the server with eligible requests.
	- Session: Session data is stored on the server (or in an external session store), while a session ID is commonly stored in a browser cookie to identify the corresponding data.
- (6) Authentication using Sessions
	- User logs in.
	- The client sends:
	- ![[Pasted image 20261013004645.png]]
	- Suppose database verifies the passwords and finds this user:
	- ![[Pasted image 20261013004707.png]]
	- The server stores the USER ID in session state.
	- ![[Pasted image 20261013004733.png]]
	- ![[Pasted image 20261013004801.png]]
	- ![[Pasted image 20261013004812.png]]
	- ![[Pasted image 20261013004824.png]]
	- ![[Pasted image 20261013004932.png]]
	- ![[Pasted image 20261013004940.png]]
	- ![[Pasted image 20261013004951.png]]
	- ![[Pasted image 20261013005002.png]]
	- ![[Pasted image 20261013005015.png]]
- (7) Problems with session based authentication
	- Server side storage (The server must store session data and retrieve it for requests.)
	- Scaling across servers (Multiple servers need access to the same session data.)
	- Session hijacking (Anyone who steals a valid session ID may be able to impersonate the user.)
	- In-memory sessions can disappear when the application process restarts.
	- Shared stores need monitoring, capacity management, expiration policies and availability planning.
#### 3.8.3 JWT Authentication
##### 3.8.3.1 Why do we need JWT ?
First consider a normal login flow.
- A user sends a username and password to the server.
- The server verifies the credentials.
- The user requests a protected API endpoint, such as `GET /api/orders`.
- The server must determine who is making that request and whether they are allowed to access the data.
The problem is that `HTTP is stateless`. Each request is independent; the server doesn't automatically remember that the previous request belonged to a logged-in user.
##### 3.8.3.2 Two common solutions are sessions and JWTs
1. Session based authentication
	- Browser sends session ID
	- Server looks up the session ID in its session store
	- Server identifies the user
2. JWT-based authentication
	- Clients sends a signed JWT
	- Server validates the token's signature and claims
	- Server identifies the user from validated claims
- The key difference: a conventional session requires a server-side session lookup, whereas a self-contained JWT can carry identity information that the server validates without looking up a session record on every request.
##### 3.8.3.3 What is JWT ?
- JWT stands for JSON Web Token. It is a compact format for representing claims - statements about a user or identity in a token.
- A token looks like this:
```
xxxxx.yyyyy.zzzzz
```
- It contains three parts separated by periods:
```
Header.Payload.Signature
```
- Header: specifies the token type and signing algorithm such as JWT and HS256.
- Payload: Contains claims such as user id, role, issuer, and expiration time.
- Signature: Allows the server to verify that the signed header and payload have not been altered, assuming the signing key remains secret or the private key remains protected.
- Here is a simplified example of a payload:
```
{
  "sub": "42",
  "name": "Jagdish",
  "role": "User",
  "iss": "my-api",
  "exp": 1792000000
}
```
- `sub`: subject, usually the user's identifier.
- `name`: a name associated with the identity.
- `role`: an example authorization-related claim.
- `iss`: issuer, the system that issued the token
- `exp`: expiration time as a Unix timestamp.
- Important: a typical signed JWT is encoded, not encrypted. Anyone who obtains it can usually decode and read its payload. Never put passwords, secrets, or sensitive personal information in it.
##### 3.8.3.4 How does JWT authentication work ?
![[Pasted image 20261013010917.png]]
![[Pasted image 20261013010926.png]]
![[Pasted image 20261013010935.png]]

This consists of:
- `Authorization`: the HTTP header carrying credentials.
- `Bearer`: tells the server what authentication scheme is being used.
- `eyJhbGciOiJIUzI1NiIs...`: the JWT itself.
#### 3.8.4 Authorization
### 3.9 Exception Handling

# 4. Caching strategies in API
- What is Caching ?
	- Caching is the process of temporarily storing data that can be reused, so we do not need to perform the same expensive operation repeatedly.
	- Consider an API, which retrieves articles from MySQL.
	- Suppose a client sends: `GET /api/articles`
	- Your API executes a MySQL query, retrieves 500 articles, converts the result into JSON and sends the response.
	- If the same client or another client requests the same data a second later, the API might perform the entire operation again.
	- But what if the article data has not changed ?
	- We could temporarily store the result of first request and reuse it for subsequent requests. That is `caching`.
- Without caching vs with caching
	- Without caching: Client `GET /api/articles` -- Server execute DB query -- MySQL 
	- With caching:
		- Client `GET /api/articles` -- Check result is cached -- true -- return data
		- Client `GET /api/articles` -- Check result is cached -- false -- MySQL
	- The important difference is that, on a cache hit, the API can avoid querying MySQL and rebuilding the same response.
	- Caching does not eliminate the database. The database remains the source of truth; cache holds a reusable  copy.
- Why do APIs need caching ?
	- Lower response time: reading an existing cached value is often faster than querying a database and processing the result again.
	- Reduced database load: If thousands of requests asks for the same popular articles, caching can reduce the number of repeated database queries.
	- Better scalability: The database has more capacity available for requests that genuinely require database operation, such as creating or updating articles.
	- Lower repeated processing: Your application may avoid repeating database mapping, serialization, and other processing, depending on what exactly it caches.
- Understand the basic terminology
	- Cache: The temporary storage holding reusable data.
	- Cache entry: One stored item, such as the result containing all published articles.
	- Cache key: The identifier used to find a stored item such as `articles:published`.
	- Cache value: The actual stored data, such as the list of published articles.
	- Cache hit: The requested item exists in the cache and can be reused.
	- Cache miss: The requested item is absent.
	- TTL (time to live): How long a cache entry is allowed to remain valid before expiration.
	- Cache invalidation: Removing a cached item when it is no longer appropriate to reuse it.
- Stale data problem
	- Suppose articles are cached and one article is updated in the database.
	- The cached list might still contain the old version until it expires. This is the stale data problem.
	- Two common ways to address it are:
		- Expiration: Let the entry expire and load fresh data on a later request.
		- Invalidation: Remove or refresh the affected cache entries when the article is updated.
- Cache expiration: How long should data stay cached ?
	- Suppose your API retrieves published articles from MySQL and stores the result in cache.
	- You configure the cache to keep the result for five minutes. This duration is called TTL (time to live).
	- After expiration, a subsequent request normally reloads the data from MySQL and caches it again.
	- Expiration does not necessarily trigger a database query immediately. It makes the entry unavailable for reuse as a valid cached value. The next request typically triggers the reload.
	- Two important expiration strategies:
		- Absolute expiration
			- The entry expires at a fixed time, measured from when it was inserted or when its expiration deadline was set.
			- Example: store an article list at 10:00 with a five-minute absolute lifetime.
				- 10:01: Cache hit.
				- 10:03: Cache hit.
				- 10:05: Entry expires, even if it was accessed at 10:04.
		- Sliding expiration
			- The expiration deadline moves forward whenever the entry is accessed.
			- Example: configure a five-minute sliding expiration.
				- 10:00: Entry is created; deadline is 10:05.
				- 10:03: Entry is accessed; deadline moves to 10:08.
				- 10:07: Entry is accessed; deadline moves to 10:12.
				- If no access occurs before the deadline, the entry expires.
- Cache Invalidation: What if the original data changes ?
	- Expiration is not the only way to handle stale data.
	- Suppose you have these cached entries:
		- articles:published
		- articles:101
		- articles:102
	- An author updates article 101. The API updates MySQL, but `article:101` still contains the old data in cache. The published article list might also contain the old data.
	- Strategy A: Expiration based refresh
		- Allow the cache entry to expire naturally. The next request reloads it.
		- Advantages: Simple to implement.
		- Disadvantages: Old data may be served until expiration, and multiple entries representing the same data can become inconsistent.
	- Strategy B: Invalidate after a successful update
		- After the database update succeeds, remove the affected entries.
		- The next request loads fresh data and repopulates the cache.
		- This is a common approach in API applications.
	- Strategy C: Update the cached value
		- Instead of removing the entry, replace the old cached value with the new one.
		- This can work, but it is harder when the updated article appears in multiple cached lists.
		- You must update every affected representation correctly.
		- For that reason, invalidation is often easier to maintain.
- Cache strategies
	- `Cache-aside`
		- Cache-aside is a common caching strategy in API applications. The application itself checks the cache and decides when to query the database.
		- Suppose a client requests: `GET /api/articles/101`
		- The application follows this sequence:
			- 1. Client requests article 101
			- 2. Application checks the cache (Key = article:101)
			- 3. Cache hit (return the article) / Cache miss (Fetch from MySQL and return the article)
		- Suppose `article 101` is updated, the application should invalidate `article:101` and any affected cache list. The next GET fetches the current record from MySQL and caches it again.
		- This is cache-aside combined with explicit invalidation.
		- Advantages:
			- Simple to implement
			- The application controls cache keys, expiration and invalidation.
			- Unrequested data does not need to be cached.
		- Disadvantages:
			- The application must manage cache misses and invalidation.
			- A missed invalidation can leave stale data in the cache.
	- `Read-through caching`
		- Read-through caching also serves reads from a cache, but there is an important difference: `the caching layer itself is responsible for loading missing data from the underlying source.`
		- With cache-aside, application code explicitly performs the miss handling:
		- Application → Check cache
             → If missing, query MySQL
             → Store result in cache
	     - With read-through:
	     - Application → Ask caching layer for data
             → Cache checks for the entry
             → If missing, cache loader fetches from MySQL
             → Cache returns the data
         - The cache loader is a component configured to retrieve the missing value.
         - Example: The API asks a caching component for `article:101`. If the entry exists, the component returns it. Otherwise, its configured loader queries MySQL, stores the result, and returns it.
         - Advantages:
	         - Read-loading logic can be centralized.
	         - Application code can be simpler when the cache library supports this pattern.
	     - Disadvantages:
		     - Requires a caching layer or abstraction that supports loading missing entries.
		     - Cache invalidation after database updates is still necessary. It does not automatically make database writes consistent with the cache.
	- `Write-through caching`
		- Write-through caching means that a write operation updates the database and the cache as part of the same write workflow.
		- Suppose an author changes an article's title:
			- 1. `PUT /api/articles/101`
			- 2. Update MySQL and update the cache
			- 3. Both stores should reflect the new value
		- For example, the new article title is written to MySQL, and the cached `article:101` entry is updated with the new title.
		- A crucial detail: MySQL and Redis do not share a normal atomic transaction. If MySQL succeeds but Redis fails, the two stores can temporarily disagree. Production implementations must define how to recover from this situation.
		- Advantages
			- Cached entries can be fresh immediately after successful writes.
			- Subsequent reads can avoid a cache miss after an update.
		- Disadvantages
			- Writes become more complex.
			- Every affected cached representation must be updated correctly.
			- Cache failures and partial writes require recovery logic.
			- Writing every record to the cache can waste resources for data that is rarely read.
	- `Write-behind caching`
		- Write-behind reverses the usual write order: the application writes to the cache first, and the database is updated later, usually asynchronously.
		- Example:
			1. An author updates an article.
			2. The application records the change in the cache.
			3. The API may acknowledge the operation before MySQL is updated.
			4. A background worker later persists the change to MySQL.
		- Advantages
			- Can reduce write latency.
			- Can batch database writes in suitable systems.
		- Disadvantages
			- If data exists only in volatile cache memory and the cache fails, changes can be lost.
			- The database may temporarily contain older data.
	- ![[Pasted image 20261015202418.png]]
	- 
- HTTP Caching Fundamentals
	- So far, we have studied caching as a general concept. Now we begin HTTP caching, which is different from caching data inside your API server.
	- What is HTTP caching ?
		- HTTP caching is a mechanism that allows HTTP responses to be stored and reused instead of transferring the same response repeatedly from the server.
		- Consider an API: `GET /api/articles`
		- Suppose the server returns a JSON response containing 100 published articles.
		- If the same client requests the same resource again, HTTP caching can sometimes avoid connecting your API server or reduce the amount of data transferred.
		- The key difference from our previous lessons is where the cached response is stored and who uses it.
	- Where can an HTTP response be cached ?
		- There are 3 common locations.
			- 1. Client cache (Browser or another HTTP client)
			- 2. Intermediary cache (CDN)
			- 3. .NET server 
		- A. Client-side caching
			- A browser or HTTP client stores a response and may reuse it for later requests.
			- Example: a public article list is allowed to remain fresh for 60 seconds. A browser may reuse its cached response during that period without sending a request to your API.
		- B. CDN caching
			- A CDN may store responses and server them to multiple clients, provided the caching rules permit it.
			- This is useful when many users request the same public resource.
			- However, a shared cache must not accidentally serve one user's private response to another user.
		- C. Server-side data caching
			- Your API server stores data internally, perhaps using `MemoryCache` or Redis, to avoid querying MySQL repeatedly.
			- This is what we studied with cache-aside.
			- HTTP caching and server-side data caching are separate mechanisms that can work together.
	- HTTP Caching Headers
		- HTTP headers are metadata sent along with an HTTP request or response. They describe the message and communicate instructions about how it should be handled.
		- For caching, headers help answer 3 questions:
			- Can this response be stored ?
			- How long can a stored response be reused ?
			- Must the cache contact the server before reusing it ?
		- Understanding request and response headers
		- HTTP Request
			- GET /api/articles HTTP/1.1
				Host: example.com
				Accept: application/json
		- HTTP Response
			- HTTP/1.1 200 OK
			- Content-Type: application/json
			- Cache-Control: public, max-age=60
	- The most important header: `Cache-Control`
		- `Cache-Control` communicate caching directives. A directive is an instruction that affects caching behavior.
		- `Cache-Control: public, max-age=60`
			- This contains two directives:
				- public: the response may be stored by shared caches as well as private caches.
				- max-age=60: the response can be considered fresh for 60 seconds after it is generated.
			- After freshness expires, a cache cannot simply reuse the response as fresh. It may need to revalidate it with the server or fetch a new response.
			- A private cache uses `max-age=60`.
			- A shared cache uses `s-maxage=300`.
		- `public` and `private` - who may store the response ?
			- public: `Cache-Control: public, max-age=60`
				- The response may be stored by both private caches, such as browsers, and shared caches, such as CDNs.
				- Example: a genuinely public list of published articles that is identical for every user.
			- private: `Cache-Control: private, max-age=60`
				- The response is intended for a private cache, such as the individual user's browser, and must not be stored by a shared cache.
				- Example: a response containing information specific to the currently authenticated user.
		- `no-cache` vs `no-store`
			- no-cache: `Cache-Control: no-cache`
				- A cache may store the response, but it must validate the stored response with the origin server before reusing it.
				- This can save bandwidth when the server confirms that the cached response has not changed.
				- Can help avoid retransmitting an unchanged body.
			- no-store: `Cache-Control: no-store`
				- Caches are instructed not to store the request or response for reuse.
				- Prevent HTTP cache storage.
		- `must-revalidate` - What if a cached response has expired ?
			- `Cache-Control: max-age=60, must-revalidate`
				- This allows reuse while the response is fresh. Once it becomes stale, the cache must successfully validate it before reusing it.
				- This is useful when serving an expired response without checking with the origin would be unacceptable.
				- `no-cache`: validation is required before reuse, even while the stored response would otherwise be fresh.
				- `must-revalidate`: validation is required after the response becomes stale.
				- can be used with both `public` and `private` in the `Cache-Control` header.
	- ![[Pasted image 20261016101046.png]]
# 5. Redis
# 6. API Versioning
- What is API versioning ?
	- API versioning is a technique that allows us to maintain multiple versions of an API so that existing clients continue working while we introduce changes for new clients.
	- Consider an endpoint `GET /api/articles/10`
	- Suppose a client calls the endpoint and receives the following JSON:
	- {
		  "articleId": 10,
		  "title": "Introduction to C#",
		  "authorName": "Jagdish"
		}
	- Now you decide to change the response structure to:
	- {
		  "id": 10,
		  "title": "Introduction to C#",
		  "author": {
		    "name": "Jagdish"
		  }
		}
	- Your new structure be better designed, but an existing client might expect `articleId` and `authorName`. Its code could stop working.
	- API versioning solves this problem by allowing both versions to coexist.
- How does versioning solve the problem ?
	- API v1 - Existing clients
		- `GET /api/v1/articles/10`
	- API v2 - New clients
		- `GET /api/v2/articles/10`
	- Both versions can use the same database and business logic while returning different response formats.
	- The key idea is that introducing v2 does not automatically require breaking v1. Existing clients can continue using v1 while new clients adopt v2.
- Breaking vs Non-Breaking changes
	- This distinction determines when versioning may be necessary.
	- ![[Pasted image 20261016232204.png]]
- What exactly is being versioned ?
	- An API is a contract between the server and its clients. That contract includes:
		- Routes: where clients send requests
		- Request formats: parameters, JSON fields and headers
		- Response formats: JSON structure and data types
		- Behavior: what the endpoint does and what errors it returns.
	- Versioning manages changes to this contract. It does not necessarily mean creating a separate database or duplicating the entire application.
	- For example, v1 and v2 can share the same MySQL `ARTICLE` table but map its data to different response DTOs.
- API Versioning Techniques
	- URL path versioning
		- The version is included directly in the endpoint URL.
		- Example:
			- V1: `GET /api/v1/articles/10`
			- V2: `GET /api/v2/articles/10`
		- The server routes the request to the corresponding version's endpoint.
		- Advantages:
			- Easy to understand and test in a browser or Postman.
			- Version is visible in logs and URLs.
		- Disadvantages:
			- Different versions have different URLs.
			- Clients must change their URLs when migrating.
	- Query-string versioning
		- The version is supplied as a query parameter.
		- Example:
			- V1: `GET /api/articles/10?version=1`
			- V2: `GET /api/articles/10?version=2`
		- The route remains the same. The server reads the `version` parameter and selects the appropriate implementation.
		- Advantages:
			- The base endpoint remains unchanged.
			- Easy to experiment with different versions in Postman.
		- Disadvantages:
			- Version information is mixed with other query parameters.
			- Routing and validation need to handle the parameter correctly.
	- Custom request-header versioning
		- The client sends the version in an HTTP header instead of putting it in the URL.
		- Example:
			- GET /api/articles/10 HTTP/1.1
			- Host: example.com
			- api-version: 2
		- Here, `api-version: 2` is a custom header chosen by the API developer.
		- The URL stays the same, but the server reads the header to determine the requested version.
		- Advantages
			- URLs remain clean.
			- Version information is separate from resource identification.
		- Disadvantages
			- The version is less visible when someone copies a URL.
			- Clients and tools must send the correct header.
	- Media-type versioning (Accept header)
		- This technique uses HTTP content negotiation. The client identifies the representation it wants through the `Accept` header.
		- Example:
			- `Accept: application/vnd.myapi.v2+json`
		- Here, `application/vnd.myapi.v2+json` is a custom media type representing the v2 JSON format.
		- The server reads the requested media type and returns the appropriate representation.
		- Advantages:
			- The URL can remain unchanged even when response formats evolve.
		- Disadvantages:
			- More complex to configure and debug.
			- Clients must construct the correct `Accept` header.
			- The server must explicitly map media types to versions.
# 7. API Documentation using Swagger
# 8. Using Postman for API Testing
