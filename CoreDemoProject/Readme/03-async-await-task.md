# WHAT THIS FILE CONTAINS:
	How async/await and Task works

### 1. Why async/await Exists ? (Sync vs Async)
Compare what happens when you API queries MySQL (which takes ~ 20ms over the network):

	Synchronous:
		connection.Open(); // Thread FREEZES for 20ms doing nothing
		command.ExecuteReader();
	If 200 users call API at once, 200 server threads sit frozen waiting for MySQL

	Asynchronous:
		await connection.Open(); // Thread if FREED to serve other users
		await command.ExecuteReaderAsync(); 

	When execution hits `await`, the CPU thread is released back to the thread pool to 
	handle other incoming requests. As soon as MySQL sends bytes back, .NET grabs an 
	available thread and resumes your method right on the next line.


### 2. What is `Task` and `Task<T>` ?
We can think of `Task<T>` as "a receipt/promize for a result of type T that isn't ready yet".
	Sync vs Async return type:
		void - Task
		string? - Task<string?>
		Response<dto> - Task<Response<dto>>

- Task is a class → allocated on the heap (managed by the Garbage Collector).
- ValueTask is a struct → lives on the stack, so no heap memory is allocated if the method finishes immediately without actually needing to wait!


### 3. What does `await using` mean ?
In `FrameworkDemo` we wrote:
	using (MySqlConnection connection = DbConnection.Create()) {
		...
	} // calls connection.Dispose() synchronously

In `.NET 10`:
	await using MySqlConnection connection = _connectionFactory.Create();

- `await using` calls `DisposeAsync()`.
- Dispose() (using): Runs synchronously. If cleanup needs network or disk I/O. the thread freezes and waits until it finishes.
- DisposeAsync() (await using): Runs asynchronously (returns a ValueTask that await using awaits). If cleanup needs to talk to MySQL over the network or flush a stream, the CPU thread is released while waiting, just like any other await.


### Why DisposeAsync() Returns ValueTask
- 99% of the time, DisposeAsync() just puts the connection back into the in-memory connection pool — zero network I/O, done instantly.
- 1% of the time (e.g., rolling back an uncommitted transaction over the network), it actually has to await network I/O.