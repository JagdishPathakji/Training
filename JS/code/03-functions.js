/* Ways to define a function */

// Because function declarations are fully hoisted during the creation phase, you can call them before they appear in the file

// function declaration
// hoisting is done, own this
function add(a,b) {
    return a+b
}

// function expression
// TDZ for let and const, own this
const substract = function(a,b) {
    return a-b
}

// arrow function
// TDZ for let and const, inherits this from outer scope
const multiply = (a,b) => a*b

// rest parameters
// Collects all remaining arguments into a real array. Must be the last parameter.
function sum(multiplier, ...numbers) {
  return numbers.reduce(function (acc, n) {
    return acc + n * multiplier;
  }, 0);
}

sum(2, 1, 2, 3); // multiplier = 2, numbers = [1, 2, 3] → 12

// Primitives (numbers, strings, booleans) are copied—changing the parameter inside the function never affects the outside variable.

// Objects & Arrays pass a copy of their reference—mutating a property/element inside the function does mutate the original outside.    