> This file contains String and Array datatype in JS.

### Strings
Strings are immutable. Whenever we apply methods on string in js then original string remains as it is and new string is created with the applied changes. 

```js
let str = "   apna college   ";
str = str.trim()
str.toUpperCase()
str.toLowerCase()
str.slice(2,4)  // index 2 and 3
str.indexOf("a") // 0
str.indexOf("2") // -1
str.replace("apna","tera")
```

### Arrays
Array is simply a linear collection of things. Arrays are mutable in nature whereas strings are immutable in nature.
```js
let students = ["a","b","c"]
let num = [1,2,3,4]
let info = ["jag",21]
```

##### Array methods
1. Push - add to end
2. Pop - delete from end
3. Unshift - add to start
4. Shift - delete from start
5. arr.indexOf("mango") // index or -1
6. arr.includes("manogo") // True of False
7. arr1.concat(arr2) // returns new array
8. arr.reverse() // does in original
9. Slice:-
For Slice method, the mutable property of array does not works. The Slice method creates a new array from the original array and original array remains the same.
10. Splice:-
For Splice with only one argument works same as Slice. The splice will make changes in real array and does not creates any new array.
11. colors.sort()