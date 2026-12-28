/*
An array is an ordered collection of values, indexed from 0. It can hold mixed types and can grow or shrink.
*/

let a = [10, "hi", true, {x:1}, [2,3]]
console.log(a.length)
console.log(a[0])
console.log(typeof a)
console.log(Array.isArray(a))

/*
ways to create
*/
let a1 = [1,2,3]
let a2 = new Array(1,2,3)
let a3 = Array.of(1,2,3)
let a4 = Array.from("abc")
console.log(a1,a2,a3,a4)

/* 
Memory and mutability
Array are objects, so a variable holds a reference. Unlike strings, they are mutable.
*/
let x = [1, 2];
let y = x; // same array, not a copy
y.push(3);
console.log(x===y)
let shallow = [...x]
let deep = structuredClone(x)
x.push(4);
console.log(x===shallow)
console.log(x===deep)
console.log(shallow)
console.log(deep)