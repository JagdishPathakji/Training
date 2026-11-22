# dynamic, var, object and generics in C#
There four are related to types, but they serve different purposes:
- dynamic: asks C# to resolve member access and operations at runtime.
- var: asks the compiler to infer a variable's type from its initial value.
- object: a general-purpose type that can hold values of many types, but usually requires casting to use them as their original type.
- Generics: let you write reusable code that works with a specific type while preserving compile-time safety.

## 1. dynamic
#### What is it
dynamic tells the compiler: "Allows this operation now; check whether it works when the program runs".
```csharp
dynamic value = "Hello";
Console.WriteLine(value.Length);
```
This works. The compiler does not verify that Length exists on value at compile time. At runtime, C# sees that the actual value is a string and performs the operation.

Now consider:
```csharp
dynamic value = 42;
Console.WriteLine(value.Length);
```
This compiles, but fails at runtime because an int does not have a Length member. The failure is typically a RuntimeBinderException.

#### How it works
The compiler defers certain operations - such as member access, method calls, and operators - until runtime. The actual object still has a real runtime type, such as string or int; dynamic just changes when C# checks the operation.

#### When to use it
Use dynamic when the type or shape of a value genuinenly cannot be known at compile time - for example, suppose an external service returns JSON, and you want to inspect its fields without first creating an C# class for the response. We can deserialize that json and take it in a dynamic type. Avoid it for ordinary application data when you know the expected type. It can hide mistakes until runtime. Reassigning it makes the variable refer to a value with a different runtime type.



## 2. var
#### What is it
var tells the compiler: "Infer this variable's type from the value I'm assigning".
```csharp
var age = 26; // int 
age = 25; // allowed
age = "jagdish"; // not allowed
```

#### How it works
The compiler examines the expression on the right side when the variable is declared and determines its type. var doesn't make things dynamically typed. It determines the type from the right side expression. A variable declared with var must have an initializer always. 

#### When to use it
Use var when the type is clear from the assigned value, especially long or obvious type names. Use an explicit type if var would make the code harder to understand.
var is a compile-time inference, not "any type" and not same as dynamic.

With var, the compiler determines the variable’s actual, fixed type at compile time from its initializer. It then treats the variable just like one declared with that type.

So var saves you from writing the type name; it does not make the variable’s type change or defer type checking to runtime. It also needs an initializer so the compiler has a type to infer.



## 3. object
#### What is it
object is the C# keyword for System.Object, a common base type for most C# types. A variable of type object can refer to values from different types.
```csharp
object value = "jagdish";
value = 20;
value = true;
```
But the variable's declared type remains object. To use a value as its specific type, you generally need to cast it.
```csharp
object value = "Hello";
string text = (string)value;
Console.WriteLine(text.Length);
```

#### When to use it
Use object when a general object reference is genuinely required. Use object when you genuinely want to accept different types through one common interface and don’t need to preserve their types for further operations.



## 4. Generic
#### What they are
Generics let you write a class, method, or collection that works with a type supplied by the caller. A placeholder such as T represents that type.

#### How they work
The type parameter is selected when the code is used. The compiler then checks the use against that type. For example, with List<int>, the compiler knows the list contains integers, so you can retrieve an int without casting. Generics can also have constraints that limit which types are allowed.

#### When to use them
Use generics when you want reusable code that works with different types without giving up type safety. Common examples include:
- List<T> and Dictionary<TKey, TValue>
- Reusable methods and classes
- APIs that should accept and return a known type chosen by the caller



## When to use dynamic and when to use Generic ?
Use generics when you want reusable code that works with different types, but each use still has a specific type the compiler can check. The compiler knows the type for each call. If you try to use a value incorrectly, it can often report the problem before the program runs.

Use dynamic when the type or structure is not known to your C# code until runtime, and you need to access its members without a class or interface describing them.

Rule of thumb: Use generics when you know the kind of operation your code needs to perform, and want it to work safely with multiple types. Use dynamic only when the shape or members of the value are genuinely unknown until runtime. For normal, predictable data, prefer a concrete type or model over dynamic.