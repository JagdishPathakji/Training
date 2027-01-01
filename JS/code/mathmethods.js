/*
Math is a built-in static object. 
All of its properties and methods are called directly on Math, and it only works with numbers (not BigInt). 
*/

console.log(Math.PI)
console.log(Math.E)
console.log(Math.SQRT2)

const val1 = 4.7
const val2 = 4.3
const val3 = -4.3
const val4 = -4.7

console.log(Math.round(val1))
console.log(Math.round(val2))
console.log(Math.round(val3))
console.log(Math.round(val4))

console.log(Math.floor(val1))
console.log(Math.floor(val2))
console.log(Math.floor(val3))
console.log(Math.floor(val4))

console.log(Math.ceil(val1))
console.log(Math.ceil(val2))
console.log(Math.ceil(val3))
console.log(Math.ceil(val4))

console.log(Math.trunc(val1))
console.log(Math.trunc(val2))
console.log(Math.trunc(val3))
console.log(Math.trunc(val4))

// spread because they don't accept arrays directly
const scores = [45, 92, 18, 76];
console.log(Math.max(scores));    // NaN!
console.log(Math.max(...scores)); // 92

// Powers & Roots
Math.pow(2, 3);    // 8   (modern equivalent: 2 ** 3)
Math.sqrt(16);     // 4   (square root)
Math.cbrt(27);     // 3   (cube root)

// floating point precision problem
// Fix: toFixed() returns a STRING — wrap in Number() to keep it numeric
console.log(0.1 + 0.2); // 0.30000000000000004
console.log(Number((0.1 + 0.2).toFixed(2))); // 0.3

// Math.random() returns a floating-point number in the range [0, 1) — it can be 0, and it will never be 1.
console.log(Math.floor(Math.random() * 10)); // 0 to 9