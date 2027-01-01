// Ways to create
const a1 = [1,2,3,4]
const b1 = new Array(3) // length 3 with no values
const c = new Array(1,2,3,4) // [1,2,3,4]
const d = Array.of(3) // [3]
const e = Array.from("abc") // ['a','b','c'] (from iterables)

// Verify the type
console.log(typeof [1,2]) // "object"
console.log(Array.isArray([1,2])) // true
console.log([1,2] instanceof Array)

/*
Modifying length directly mutates the array:
    Inreasing length creates empty slots
    Decreasing length deletes elements from the end
*/
const arr = [1, 2, 3, 4];
arr.length = 2; // [1, 2] (3 and 4 are deleted)
arr.length = 5; // [1, 2, <3 empty items>]
arr.length = 0; // [] (fastest way to clear an array in-place)

/*
Because arrays are objects, you can attach string keys or negative numbers, which are ignored by length and all array methods
*/
const arr1 = [10, 20];
arr1.foo = "bar";
arr1[-1] = "baz";
console.log(arr1.length); // 2 (unchanged)

/*
A hole is a missing index key—not an element with the value undefined.
*/
const sparse = [1, , 3];          // Hole at index 1
const dense  = [1, undefined, 3]; // Key "1" exists with value undefined

console.log(1 in sparse); // false (hole)
console.log(1 in dense);  // true  (exists)

/*
Mutating methods (modify in place)
= push(...items) - add to end - new length is returned
= pop() - remove from end - removed element is returned
= unshift(...items) - add to start (o(n) shift) - new length is returned
= shift() - remove first (o(n) shift) - removed element is returned
= sort(compareFn) - sort in place - same array reference is returned
= reverse() - reverse in place - same array array reference is returned
*/
const cart = ["apple", "banana"];
cart.push("orange");   // returns 3 - ["apple", "banana", "orange"]
const last = cart.pop(); // returns "orange" - ["apple", "banana"]

const queue = ["user1", "user2"];
queue.unshift("vip");  // returns 3 - ["vip", "user1", "user2"] (slow on large arrays)
const next = queue.shift(); // returns "vip" - ["user1", "user2"]

/* sort() vs toSorted() */
// By default (no arguments), JavaScript converts every element to a string and compares them by UTF-16 code unit values (lexicographical order).
console.log([10, 2, 1, 20].sort()); // [1, 10, 2, 20] → "1" < "10" < "2" < "20"
console.log(["b", "A", "a"].sort()); // ["A", "a", "b"] → uppercase "A" (65) < lowercase "a" (97)



const scores = [40, 5, 100, 20];
// Ascending (mutates scores)
scores.sort((a, b) => a - b);
console.log(scores); // [5, 20, 40, 100]

// Descending (mutates scores)
scores.sort((a, b) => b - a);
console.log(scores); // [100, 40, 20, 5]

const scores2 = [40, 5, 100, 20];

const asc = scores2.toSorted((a, b) => a - b);
console.log(asc);    // [5, 20, 40, 100]
console.log(scores2); // [40, 5, 100, 20] (unchanged!)

const desc = scores2.toSorted((a, b) => b - a);
console.log(desc);   // [100, 40, 20, 5]
console.log(scores2); // [40, 5, 100, 20] (unchanged!)


/*
Iteration methods
= map() - new array is returned, same length, chainable
= filter() - new array, subset based on condition, chainable
= reduce() - single accumulated value, chainable
= forEach() - always returns undefined, cannot break, non chainable
= toSorted(compareFn) - copy of sort()
= toReversed() - copy of reverse()
*/
const loopforeach = [10,20,30]
let total = 0


loopforeach.forEach((value,index) => {
    if(value === 20) return // continue, not break
    console.log(`Item ${index}: ${value}`)
    total += value
})
console.log(`Total using forEach ${total}`)


const mapfunction = [10,20,30]
console.log(mapfunction.map((element, index, array) => {
    return element * 2
}))


const filterfunction = [1,2,3,4,5,6]
console.log(filterfunction.filter((element,index,array) => {
    if (element % 2 == 0) {
        return true
    }

    return false
}))


// Always pass initialValue. If omitted:
// - Empty array [] throws a TypeError.
// - accumulator starts as index 0 and iteration begins at index 
const reducefunction = [1,2,3,4,5,6,7,8]
console.log(reducefunction.reduce((acc,element,index,array) => {
    return (acc = acc + element)
}, 9))


/*
Mutability
const prevents reassigning the memory address—it does not freeze the data inside the Heap.
*/ 
const a = [1, 2, 3]; // Heap allocates [1, 2, 3] at address 0x001
const b = a; // 'b' copies the ADDRESS 0x001, NOT the elements

b.push(4); // Modifies the array at 0x001
console.log(a); // [1, 2, 3, 4]  (Both 'a' and 'b' see the change!)