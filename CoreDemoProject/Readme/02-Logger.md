# WHAT THIS FILE CONTAINS:
	How Logging and Correlation ID is added in the flow

### Why `partial class` and `partial void` with No Body in `LogMessages.cs` ?
`partial` class means class is split across two or more `.cs` files, and the compiler stiches them together into ONE class when compiling.

With source generators, we write File #1 (the declaration), and the compiler writes the File #2 (the implementation) automatically at build time.
