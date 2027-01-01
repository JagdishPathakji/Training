> This file contains details about arrays in javascript

### What js array actually is ?
- In js, an Array is not a distinct primitive datatype - it is a specialized Object (typeof [] === "object"). 
- Use Array.isArray(val) to check if something is an array.

### Core characteristics
- Zero indexed
- arr[0] === arr["0"]
- Can hold mixed types simultaneously

### Ways to create them
> shown in code

### Array memory management and mutability
In Js, primitive values are stored directly in the stack and are immutable. Arrays are objects, so they live in the heap and are mutable.

> demo shown in code 

- a (the variable + its reference/pointer) lives on the Stack.
- [1, 2, 3] (the actual array data) lives on the Heap.
STACK (Execution Context)              HEAP (Dynamic Memory)
┌──────────────────────────┐          ┌──────────────────────────┐
│  a  ──>  [ref: 0x001]  ──┼─────────>│  0x001: [ 1, 2, 3 ]      │
└──────────────────────────┘          └──────────────────────────┘

### Deep Copy vs Shallow Copy
There are 3 ways to copy an array"
    1. Reference Copy (const b = a)
    = Here, we did not buy a new box. Both a and b are just two labels stuck on the exact same box
    = Change anything through b, and a sees it immediately

    2. Shallow Copy ([...a], Array.from(a))
    = We bought a new outer box and copied top level contents inside
    = For normal (flat) arrays of primitives, the values themselves are copied - completely independent
    = For nested arrays/objects ([1, [2,3]]), only memory address pointing to [2,3] is copied, both outer boxes still point to same inner array

    3. Deep Copy (structuredClone(a))
    = We bought a new outer box, and walked into every nested array/object inside it and built brand new boxes for all of them too
    = Nothing is shared at any depth. Changing anything anywhere in the copy never touches the original 