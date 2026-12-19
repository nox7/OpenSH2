# Project Code Style Guide

## General Rules
- Use 2-space indentation for C#
- Avoid trailing whitespace at the end of lines
- Use UTF-8 file encoding
- It is better if code is verbose and spacious rather than compact in style
- Parameter lists longer than two parameters should favor being placed on multiple lines
  - Don't:
  ```
  public someFunc(x,y,z,a,b,c)
  ```
  - Do
  ```
  public someFunc(
    x,
    y,
    z,
    a,
    b,
    c
    )
  ```

## Naming Conventions
- **Classes & Interfaces & Functions** PascalCase (E.g., MyClass)

## C#
- **Constants**: Use UPPER_SNAKE_CASE
- Use .NET style doc comments for classes, functions, members, and complex logic
  - Don't use "//" style comments for documentation of classes, functions, or members/properties - for inline code it is okay
  - E.g. do:
  ```csharp
    /// <summary>Example</summary>
  ```
  - Do not add empty documentation/summary blocks
- Write cleanly formatted code and avoid line-stuffing after semicolons. Value putting code on individual lines.
  - Do not: `var model = db.Set<XYX>.Entity(); model.Remove(); Console.WriteLine()`
  - Do:
  ```csharp
    var model = db.Set<XYZ>.Entity();
    model.Remove();
    Console.WriteLine()
  ```
- Use double spacing to separate if condition blocks or complex logic in code bodies. For example, if an if condition is a validation step and will throw or return, then code that comes after it should have a newline between the condition code and the return.
  - E.g.;
  ```csharp
    if (string.IsNullOrEmpty(someVariable)) {
      throw new ValidationException("XYZ");
    }

    someVariable.ToString();
  ```
  Notice the empty line between the throw conditional block and the code following after it
- Prefer to put individual database models in their own files. Do not define multiple model classes in one file
- Attributes should be above their defining line and not on the same line
  - Except when in function parameter list. They can be adjacent to the defined parameter.

### Common-Subject Code Group Syntax
Favor adding new lines between code that may be assigning properties to a single object near other code assigning or creating other objects. For example:

Do not:
```cs
var someObject1 = new();
someObject1.Prop1 = x
someObject1.Prop2 = y
var someObject2 = new();
someObject2.Prop1 = x
someObject2.Prop2 = y
```

Do
```cs
var someObject1 = new();
someObject1.Prop1 = x
someObject1.Prop2 = y

var someObject2 = new();
someObject2.Prop1 = x
someObject2.Prop2 = y
```

The new line is an important "separation of concerns"

### Compact Code Blocks and Conditions Bodies
Always use brackets for control structures like if statements and their bodies and for loops and their bodies.

Do not:
```cs
for (...)
  Console.WriteLine();

if (...)
  Console.WriteLine();
```

Do:
```cs
for (...)
{
  Console.WriteLine();
}

if (...)
{
  Console.WriteLine();
}
```

### Variable Assignment Blocks
In the event there are segments of code with more than one variable assignment in a row, a newline should be added at the end of all variable assignment for those lines.

Do not:
```cs
var x = 1;
var y = 2;
var z = 3;
var w = 4;
x = y + z;
Console.WriteLine("XYZ");
```

Do:
```cs
var x = 1;
var y = 2;
var z = 3;
var w = 4;

x = y + z;
Console.WriteLine("XYZ");
```