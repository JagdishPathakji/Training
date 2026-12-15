# OrmLite vs MySqlConnection in .NET

OrmLite is built on top of MySqlConnection. When OrmLite runs a query, it opens a MySqlConnection underneath and uses it. So the choice is really between two ways of working:
<br>
    - `MySqlConnection directly` - you write the SQL text yourself, send it, read the rows one by one, and copy each column into your C# object by hand.<br>
    - `OrmLite` - you hand it a C# class and lambda function. It writes the SQL, sends it, and fill the objects for you.
<br>
OrmLite only automates the writing and the copying. The database still does the real work.

## Where the time actually goes ?
For one query, the time is spent roughly in this order of cost:
1. The database finding and combining rows. This dominates. Missing indexes, scanning a huge table, and sorting big results all live here.
2. The trip over the  network. Every query has a fixed delay even a tiny one.
3. Sending the rows back. More rows and more columns ean more data to move.
4. Turning rows into C# objects. This is where OrmLite and hand-written code differ, and it is tiny.

The difference between OrmLite and raw MySqlConnection is a few microseconds per row. A badly indexed join costs milliseconds or seconds. So tuning the query almost always matters far more than picking the library.

## When yo use which ?
Use OrmLite when:
1. Doing everyday inserts, updates, delets, and "get by id" lookups. The speed difference is not measurable here, and we save a lot of typing and avoid typos in column names.
2. You want the compiler to catch mistakes. If you rename a property, OrmLite code breaks at build time. A raw SQL string breaks only when it runs.
3. Joins are simple, say two or three tables and plain conditions. OrmLite handles these fine.
4. You want to avoid writing the same copy-column-to-property code over and over.

Use MySqlConnection directly when:
1. Loading lots of rows at once. OrmLite's bulk insert mostly sends one insert per row, which is slow for tens of thousands of rows. MySqlConnector's  single multi-row insert is much faster.
2. Reading millions of rows. Reading with a data reader lets you process one row at a time without holding everything in memory. OrmLite normally builds the full list in memory first.
3. Grouping, subqueries, and multi-step queries are easier to write, read, and tune in plain SQL.
4. If one piece of code runs thousands of times per second and you have measured that mapping is the bottleneck, hand-written reading is fasted option.

## Which one to use if provided to use 10 table JOIN Query
1.  Reading millions of rows. Reading with a data reader lets you process one row at a time without holding everything in memory. OrmLite normally builds the full list in memory first.
2.  You need grouping, totals, subqueries or CASE logic. The chain gets awkward and SQL stays simple.
3.  The same table appears twice, such as Users as buyer and Users as seller. OrmLite can do it with aliases, but this is where the chain turns clumsy.