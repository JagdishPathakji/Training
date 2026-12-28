> This files contains concept about variables and datatypes in js along with Hoisting and TDZ. 

### Variables in JS
A variable is basically a data name that stores the data value. 
Example:
    age = 23;
    name = "jagdish"

### Datatypes in JS
1. Number
2. Boolean
3. String
4. Undefined
5. Null
6. Bigint
7. Symbol

### Operators in JS
1. a+b
2. a-b
3. a*b
4. a/b
5. a%b
6. a**b

### NaN in JS:
The NaN property is a value representing not-a-number.
Example:
    0/0
Also, NaN - 1 = NaN
      NaN + 1 = NaN
      NaN * 5 = NaN etc...

### Operator Precedence in JS
    () > ** > *,/,% > +,-

### let keyword
It is used to declare a variable or initialize a variable.
Example:
    let b;
    let a = 5;
It is block scoped. 

### const keyword
It is used to declare or initialize a constant value. The value of constant cannot be changed during entire program. JavaScript requires you to give it an initial value on the exact same line you declare it.
Example:
    const  pi = 3.14;
It is also block scoped.

### var keyword
It is used to declare or initialize a variable in old versions. It works same as let keyword. 
Example:
    var a = 5;
It is function scoped. `var` ignores blocks and leaks into the enclosing function or global scope. 

### Assignment operator
1. a += 1
2. a *= 2
3. a %= 2

### Unary operator
1. a++
2. a--
3. ++a
4. --a

### Identifier rules
1. letter, digits, underscores and $ can be used in variable name.
2. name must not start with digits.
3. name can begin with _ or $.
4. names are case sensitive in nature.
5. reserved keyword should not be used.

### Typscript introduction
JS can change the datatype of variable from number to boolean. Therefore, we say JS is dynamic in nature. Whereas in case of typescript, once declared or initialized a datatype of variable, we cannot change its datatype. Thus typescript can be called as sricter version of javascript.

### Hoisting and Temporal Dead Zone (TDZ)
Whenever the JS engine enters a scope (global, function or block), it runs in two distinct phases:
    1. Creation Phase (Memory Allocation): The engine scans the entire scope for declarations (var, let, const, function, class) and registers their names in memory before executing a single line of code. That registration step is `Hoisting`.

    2. Execution Phase: The engine runs the code line-by-line, assigning values and evaluating expressions.

##### How Each declaration is Hoisted
The difference between var, let/const, and function is what happens to them during the creation phase.

1. let b = 2;
It is Hoisted (registered in memory). Its state during creation phase is uninitialized (in TDZ). Access before declaration line throws `ReferenceError`.

2. const c = 3;
It is Hoisted (registered in memory). Its state during creation phase is uninitialized (in TDZ). Access before declaration line throws `ReferenceError`.

3. function foo() {}
It is Hoisted (registered in memory). Its state during creation phase is fully initialized (body included). Works completely if access before its declaration line.

4. var a = 1;
It is Hoisted (registered in memory). Its state during creation phase is initialized (to undefined). Returns undefined if access before its declaration line.

##### What is TDZ
The TDZ is the period between:
- start: entering the block/scope where let or const is declared.
- end: the exact line where the declaration is evaluated and initialized.


##### Example for TDZ working
{

    try {
        console.log(a);
    } catch (err) {
        console.log("Block read before init:", err.name, "-", err.message);
    }

    try {
        console.log(typeof a); 
    } catch (err) {
        console.log("typeof in TDZ:", err.name, "-", err.message);
    }

    let a = 10;
    console.log("After init:", a);
}

1. Creation Phase (Entering {)
- Trigger: As soon as the JS engine hits the opening brace { of this block, it creates a new Block Lexical Environment.
- Hoisting happens here: Before running line 1 inside the block, the engine scans the entire block for let, const, and class declarations.
- Memory registration: It finds let a = 10; near the bottom and registers the name a in this block's memory record.
- Initial state: It marks a as <uninitialized> (unlike var, it does not set it to undefined).
- TDZ starts: Because a is registered in memory as <uninitialized>, the Temporal Dead Zone for a starts right here at the opening {.

2. Execution Phase (Running Line-by-Line)
- First try block (console.log(a)):
    The engine looks up a in the current block's Lexical Environment.
    It finds a immediately (it does not look outside the block).
    It sees a is marked <uninitialized> and immediately throws a ReferenceError: Cannot access 'a' before initialization.
    The catch (err) block catches it and logs the error name and message.

- Second try block (console.log(typeof a)):
    Normally, typeof undeclaredVar safely returns "undefined".
    Here, a is declared in this scope (hoisted during the Creation Phase), just not initialized yet.
    Checking its type while it is <uninitialized> still throws the same ReferenceError, which the second catch block prints.

- Line let a = 10;:
    The engine finally reaches the declaration line.
    It evaluates 10 and updates the existing a slot in memory from <uninitialized> to 10.
    TDZ ends here: From this point onward, a is fully initialized and readable.

- Final line (console.log("After init:", a)):
    The engine looks up a, sees 10, and prints After init: 10.

3. Exiting the Block (})
- Once the engine hits the closing }, the Block Lexical Environment (and a inside it) is popped off/discarded and becomes eligible for garbage collection.

### Null and Undefined in JS
1. Undefined: A variable that has not been assigned a value is of type undefined. 
Example:
    let a;
    console.log(typeof a) // undefined

2. Null: The null represents the intentianal absence of any object value. 
Example:
    let a = null;
    console.log(typeof a) // null

### String in JS
Strings are text or sequence of characters. 
Example:
    let name = "TONY STARK";
JS has zero based indexing. Hence, name[0] == 'T', name[1] == 'O', etc.

We can find length of our string by variablename.length.
Example:
    name.length

We can concate our strings in JS using + operator. 
Example:
    let fname = "tony"
    let lname = "stark"
    let fullname = fname + " " + lname

### Alerts and prompts
alert("something is good")
let value = prompt("enter a input")
console.log()
console.warn()
console.error()