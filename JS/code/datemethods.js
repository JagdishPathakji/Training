// A Date object does not store a timezone (like "IST" or "EST"). It only stores a single UTC timestamp: the number of milliseconds since Jan 1, 1970, 00:00:00 UTC.

// date.getTime() always returns the number of milliseconds elapsed since the Unix Epoch: (UTC)

// 1. Right now (current date & time)
const now = new Date();
console.log(now)

// 2. From milliseconds since Jan 1, 1970 UTC
// Z - UTC time — means zero offset from UTC (+00:00)
const epoch = new Date(0); // 1970-01-01T00:00:00.000Z
console.log(epoch)

// 3. 
const d1 = new Date("2027-01-01T17:30:00Z"); // UTC time
const d2 = new Date("2027-01-01T17:30:00");  // Local time

// 4. From numeric components: (year, monthIndex, day, hours, mins, secs, ms)
// WARNING: monthIndex is 0-BASED! (0 = January, 11 = December)
const d3 = new Date(2027, 0, 1, 17, 30, 0);  // Jan 1, 2027 5:30 PM (local)
console.log(d3)
const d4 = new Date(Date.UTC(2027, 0, 1, 17, 30, 0));
// International Organization for Standardization
// UTC TIME
console.log(d4.toISOString()); // "2027-01-01T17:30:00.000Z"
// LOCAL TIME
console.log(d4.toString())



// consider this date
const d = new Date("2027-01-01T12:00:00.000Z");
console.log(d.getFullYear(), d.getUTCFullYear())
console.log(d.getMonth(), d.getUTCMonth())
console.log(d.getDate(), d.getUTCDate())
console.log(d.getDay(), d.getUTCDay())
console.log(d.getHours(), d.getUTCHours())
console.log(d.getMinutes(), d.getUTCMinutes())
console.log(d.getSeconds(), d.getUTCSeconds())


// comparing dates and calculating differences
const start = new Date("2027-01-01");
const end = new Date("2027-01-11");

// Comparison operators automatically coerce Dates to milliseconds
console.log(end > start);                  // true
console.log(start.getTime() === end.getTime()); // false

// Difference in milliseconds → convert to days
const diffMs = end - start;                // 864000000 ms
const diffDays = diffMs / (1000 * 60 * 60 * 24);
console.log(diffDays);                     // 10