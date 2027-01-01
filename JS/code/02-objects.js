/* ways to create */
const a = { name: "Jagdish", age: 22 }; // Object literal (preferred)
const b = new Object();  // Constructor (rarely used)

/* CRUD */
const user = { name: "Amy", "full name": "Amy Lee", age: 25 };
console.log(user.name)
const key = "age";
console.log(user[key])

// Add / Update
user.role = "dev"; 
user.age = 26;    

// Delete 
delete user.role;
console.log("role" in user);     // false


/* Computed property names */
const field = "email";
const id = 1;

const record = {
  [field]: "amy@example.com",
  [`user_${id}`]: true,
};
console.log(record)
// { email: "amy@example.com", user_1: true }


/* Object destructing */
const user1 = { 
    name: "jagdish",
    age: 25,
    address: {
        city: "mumbai"
    }
}

const { name, age: userAge, role="guest"} = user1
console.log(name, userAge, role)

// Nested destructuring
const { address: { city } } = user1;
console.log(city)

const user3 = { name: "Amy" };

console.log(Object.hasOwn(user3, "name"));     // true
console.log(Object.hasOwn(user3, "toString")); // false (inherited)
console.log("toString" in user3);              // true  ('in' checks prototype chain too)

/* Inspecting objects */
console.log(Object.keys(user3))
console.log(Object.values(user3))
// Object.entries(obj) only converts the top-level key–value pairs of an object. It does not flatten or recurse into nested objects.
console.log(Object.entries(user3))

/* Reference copy */
const a3 = { name: "Amy", address: { city: "Mumbai" } };
const b3 = a3;

b3.name = "Bob";
console.log(a3.name); // "Bob" (same object!)

const defaults = { theme: "light", settings: { fontSize: 14 } };
const overrides = { theme: "dark" };

/* Shallow copy */
// Shallow copy/merge with spread operator (preferred)
const merged = { ...defaults, ...overrides };

// Equivalent with Object.assign (pass {} first so defaults isn't mutated)
const merged2 = Object.assign({}, defaults, overrides);

merged.theme = "blue";
console.log(defaults.theme); // "light" (top-level primitive is safe)

merged.settings.fontSize = 20;
console.log(defaults.settings.fontSize); // 20 (nested object was SHARED!)


/* Deep copy */
const original = { name: "Amy", address: { city: "Mumbai" } };
const deep = structuredClone(original);

deep.address.city = "Delhi";
console.log(original.address.city); // "Mumbai" (completely independent!)