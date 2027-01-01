/*
- New string is returned: toUpperCase(), toLowerCase(), trim(), slice(), substring(), replace(), replaceAll(), charAt()
- So the original string is always untouched
*/


const str = "hello"
str[0] = "H" // throws TypeError in strict mode
console.log(str)
console.log(str.length)


// accessing characters
const s = "JavaScript";
console.log(s[0]); // undefined if out of bounds and no negative index 
console.log(s.at(-1)); // undefined at out of bounds and no -ve index
console.log(s.at(-2)); 
console.log(s.charAt(99)); // "" at out of bounds and no -ve index


// searching and checking
const file = "report_2027_final.pdf";

console.log(file.includes("2027"));      // true
console.log(file.startsWith("report"));  // true
console.log(file.endsWith(".pdf"));      // true
console.log(file.indexOf("_"));          // 6
console.log(file.lastIndexOf("_"));      // 11
console.log(file.indexOf("missing"));    // -1


// extracting substrings 
// slice(start,end) - -ve index allowed, does not swap if start > end
// substring(start,end) - -ve index treated as 0, swap if start > end
const s1 = "JavaScript";

console.log(s1.slice(0, 4));     // "Java"
console.log(s1.slice(4));        // "Script" (to end of string)
console.log(s1.slice(-6));       // "Script"
console.log(s1.slice(-6, -3));   // "Scr"
console.log(s1.slice(4, 2));     // "" (does NOT swap)

console.log(s1.substring(4, 2)); // "va" (swapped to 2, 4)
console.log(s1.substring(-3));   // "JavaScript" (-3 treated as 0)

// Case, trimming and padding
const raw = "  Hello World  ";

// Case
console.log(raw.toUpperCase());
console.log(raw.toLowerCase());

// Trimming whitespace 
console.log(raw.trim());        
console.log(raw.trimStart());   
console.log(raw.trimEnd());     

// Padding (pads UNTIL total string reaches targetLength)
console.log("5".padStart(3, "0"));   
console.log("5".padEnd(3, "."));     

// Repeating
console.log("ha".repeat(3));    

// Replacing
const text = "foo bar foo";
console.log(text.replace("foo", "baz"));     // "baz bar foo"  (FIRST match only!)
console.log(text.replaceAll("foo", "baz"));  // "baz bar baz"  (ALL matches)
console.log(text.replace(/foo/g, "baz"));    // "baz bar baz"  (RegExp global flag)

// splitting and joining
const csv = "red,green,blue";
const colors = csv.split(",");      // ["red", "green", "blue"]
const firstTwo = csv.split(",", 2); // ["red", "green"]

console.log(colors)
console.log(firstTwo)

// Split into characters
console.log("abc".split(""));                    // ["a", "b", "c"]

// Reverse a string (common interview pattern)
const reversed = "hello".split("").reverse().join(""); // "olleh"
console.log(reversed)

// localeCompare(): compares strings alphabetically respecting language
const a = "apple";
const b = "banana";

// < and > do not sort alphabetically. They compare raw UTF-16 character codes. In UTF-16, all uppercase letters (A–Z, codes 65–90) come before all lowercase letters (a–z, codes 97–122).
console.log(a.localeCompare(b)); // -1 (a comes before b)
console.log(b.localeCompare(a)); //  1 (b comes after a)
console.log(a.localeCompare(a)); //  0 (equal)