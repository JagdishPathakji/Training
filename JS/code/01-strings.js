/*
A string is a sequence of characters used to store text. It has indexing starting from 0.
*/
let a = 'single quote'
let b = "double quote"
let c = `template literal ${a}`
let s = "Hello world"
console.log(s.length)
console.log(s[0])
console.log(s.at(-1))

/* A string is always a primitive type, but new String() creates an object. We can still call methods on a primitive because JS temorarily wraps it in a String object.
*/
console.log(typeof "hi")
console.log(typeof new String("hi"))

/*
Before:  x ──┐
             ├──> "cat"
         y ──┘

After:   x ─────> "cat"
         y ─────> "dog"
Engines like V8 usually store string data on the heap, and the variable holds a reference to it.                 
*/
let x = "cat"
let y = x
y = "dog"
console.log(x)
console.log(y)

let s1 = "hello";
s1[0] = "J";           // ignored (TypeError in strict mode)
console.log(s1);       // "hello"

/*
You can reassign the variable, but you can't edit the characters. So every string method returns a new value and leaves the original alone.
*/
s1 = "J" + s1.slice(1); // creates a NEW string
console.log(s1);       // "Jello"

/* 
slice 
slice(start, end) extracts a part. end is not included.
*/
let s2 = "Hello, World"
s2.slice(0,5) // Hello
s2.slice(7);  // "World"
s.slice(-5);  // "World"  (counts from the end)
s.slice(5, 0);  // ""