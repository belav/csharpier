# 1.4.3
## What's Changed
### Fix: Formatting is slow when lambdas are nested deeply [#1954](https://github.com/belav/csharpier/pull/1954)
Each level of nested lambdas roughly doubled the time it took to format a file.

### Fix: Code nested about 200 levels deep fails with "We can't handle this deep of recursion yet." [#1954](https://github.com/belav/csharpier/pull/1954)
CSharpier now checks how much stack space is left instead of stopping at a fixed depth, so much deeper code can be formatted.

### Fix: Handle some edge cases with incomplete or deeply nested xml more gracefully [#1954](https://github.com/belav/csharpier/pull/1954)
CSharpier now returns an error for these xml files.

**Full Changelog**: https://github.com/belav/csharpier/compare/1.4.2...1.4.3
# 1.4.2
## What's Changed
### Feature: Show how many files `format` changed and list them with `--list-formatted` [#1931](https://github.com/belav/csharpier/issues/1931)
The summary printed by `format` counted every file it read, so a second run printed the same count even when it changed nothing. The summary now also shows how many files were changed.
```bash
$ dotnet csharpier format .

# 1.4.1
Formatted 2 files in 120ms.

# 1.4.2
Formatted 2 files in 120ms (1 changed).
```

The new `--list-formatted` option prints the paths of the changed files, one per line, instead of the summary. Only errors are logged, and they go to stderr, so stdout contains nothing but the paths. It cannot be used with `--write-stdout` or when piping input to CSharpier.
```bash
$ dotnet csharpier format . --list-formatted
./src/Bar.cs
./src/Foo.cs
```

### Fix: Extra blank lines around assembly attributes inside `#if` or `#region` [#1949](https://github.com/belav/csharpier/issues/1949)
CSharpier added a blank line after an assembly attribute when a directive came next. In a file that also had a using directive and a type, the next run added a second blank line before `#else`, so `check` failed on the output of `format`.
```c#
// input & expected output
using System;

#if A
[assembly: SomeAttribute]
#else
[assembly: OtherAttribute]
#endif

class ClassName { }

// 1.4.1
using System;

#if A
[assembly: SomeAttribute]

#else
[assembly: OtherAttribute]

#endif

class ClassName { }
```

### Fix: `#else` branch in a member chain loses its indentation [#1853](https://github.com/belav/csharpier/issues/1853)
```c#
// input & expected output
var longVariableName = await response
    .Content
#if NET
    .ReadAsStringAsync(cancellationToken)
#else
    .ReadAsStringAsync()
#endif
    .ConfigureAwait(false);

// 1.4.1
var longVariableName = await response
    .Content
#if NET
    .ReadAsStringAsync(cancellationToken)
#else
.ReadAsStringAsync()
#endif
    .ConfigureAwait(false);
```

### Fix: List with a directive between its items is not broken onto separate lines [#1951](https://github.com/belav/csharpier/pull/1951)
Parameter lists, argument lists, collection initializers, collection expressions and tuples with a directive between their items now break the same way they do when a comment is between their items.
```c#
// input & expected output
void MethodName(
    int someParameter,
#if DEBUG
    int otherParameter,
#endif
    int lastParameter
)
{
    CallMethod(
        someArgument,
#if DEBUG
        otherArgument,
#endif
        lastArgument
    );

    var someList = new List<int>
    {
        1,
#if DEBUG
        2,
#endif
        3,
    };
}

// 1.4.1
void MethodName(int someParameter,
#if DEBUG
    int otherParameter,
#endif
    int lastParameter)
{
    CallMethod(someArgument,
#if DEBUG
        otherArgument,
#endif
        lastArgument);

    var someList = new List<int> { 1,
#if DEBUG
        2,
#endif
        3 };
}
```

### Fix: Comment in a short member chain removes the indentation of the members after it [#1951](https://github.com/belav/csharpier/pull/1951)
```c#
// input & expected output
someObject
    // comment
    .CallMethod();

someObject
    .Property // trailing comment
    .CallMethod();

this.Property
    // comment
    .CallMethod();

// 1.4.1
someObject
// comment
.CallMethod();

someObject.Property // trailing comment
.CallMethod();

this.Property
// comment
.CallMethod();
```

**Full Changelog**: https://github.com/belav/csharpier/compare/1.4.1...1.4.2
# 1.4.1
## What's Changed
### Fix: Trailing lambda with an expression body that breaks is formatted badly [#1941](https://github.com/belav/csharpier/issues/1941)
1.4.0 started keeping the arguments before a trailing lambda on the same line as the method name. When the lambda had an expression body that did not fit on one line, the body started on the same line as the `=>` and the closing parenthesis was not moved to its own line.
```c#
// input & expected output
CallMethod(one, x =>
    x == 1 ? "one"
    : x == 2 ? "two"
    : "three"
);

CallMethod(one, x =>
    from y in x
    group y by y.Key into g
    select new
    {
        g.Key.Id,
        g.Key.Alias,
        Count = g.Count(),
    }
);

// 1.4.0
CallMethod(one, x => x == 1 ? "one"
    : x == 2 ? "two"
    : "three");

CallMethod(one, x => from y in x group y by y.Key into g select new
    {
        g.Key.Id,
        g.Key.Alias,
        Count = g.Count(),
    });
```

### Fix: Raw string literals are formatted inconsistently [#1940](https://github.com/belav/csharpier/issues/1940)
A raw string literal assigned to a variable kept its opening quotes on the same line as the `=`. In other places, such as a lambda body, an expression bodied member, a property initializer or a cast, the opening quotes moved to the next line and the contents were indented one level further than the quotes. These cases are now formatted the same way as a variable.
```c#
// input & expected output
Func<int, string> lambda = _ => """
    SomeRawString
    """;

CallMethod(_ => """
    SomeRawString
    """
);

var cast = (object)"""
    SomeRawString
    """;

class ClassName
{
    string Property { get; } = """
        SomeRawString
        """;

    string Method() => """
        SomeRawString
        """;
}

// 1.4.0
Func<int, string> lambda = _ =>
    """
        SomeRawString
        """;

CallMethod(_ =>
    """
        SomeRawString
        """
);

var cast = (object)
    """
        SomeRawString
        """;

class ClassName
{
    string Property { get; } =
        """
            SomeRawString
            """;

    string Method() =>
        """
            SomeRawString
            """;
}
```

### Fix: Warning about an unparseable csproj that is excluded by .csharpierignore [#1930](https://github.com/belav/csharpier/issues/1930)
CSharpier reads every `.csproj` under the directory it is formatting to check for a version of `CSharpier.MsBuild` that does not match the version of the CLI. This includes files excluded by `.csharpierignore`. When one of those files could not be parsed, CSharpier logged a warning that did not explain why the file was being read.  
The message is now logged at debug level and states that the file was read as part of the version check.

### Fix: Member chain does not break when it follows a parenthesized expression that breaks [#1914](https://github.com/belav/csharpier/issues/1914)
```c#
// input & expected output
var someVariable = (
    new SomeObject
    {
        Property1 = "",
        Property2 = "",
        Property3 = "",
    }
)
    .CallMethod()
    .CallMethod()
    .CallMethod()
    .CallMethod()
    .CallMethod()
    .CallMethod()
    .CallMethod();

// 1.4.0
var someVariable = (
    new SomeObject
    {
        Property1 = "",
        Property2 = "",
        Property3 = "",
    }
).CallMethod().CallMethod().CallMethod().CallMethod().CallMethod().CallMethod().CallMethod();
```

### Fix: #region inside a disabled #if loses its indentation when another #if is in the file [#1840](https://github.com/belav/csharpier/issues/1840)
```c#
// input & expected output
#if D1
public class A
{
    #region R
    class B { }
    #endregion
}
#endif

public class C
{
#if D2
    public int V;
#endif
}

// 1.4.0
#if D1
public class A
{
#region R
    class B { }
#endregion
}
#endif

public class C
{
#if D2
    public int V;
#endif
}
```

**Full Changelog**: https://github.com/belav/csharpier/compare/1.4.0...1.4.1
# 1.4.0
## Breaking Changes
### Drop support for net8.0 and net9.0 [#1888](https://github.com/belav/csharpier/issues/1888)
CSharpier and CSharpier.MsBuild now target `net10.0` and `net11.0`. CSharpier.Core targets `net10.0`, `net11.0` and `netstandard2.0`.

## What's Changed
### Feature: Support for .NET 11 and C# 15 [#1888](https://github.com/belav/csharpier/issues/1888)
CSharpier now supports the new syntax in C# 15.
```c#
public union Pet(Cat, Dog, Bird);

public closed record GateState;

HashSet<string> set = [with(StringComparer.OrdinalIgnoreCase), "Hello", "HELLO", "hello"];

outer:
for (int row = 0; row < grid.Height; row++)
{
    for (int column = 0; column < grid.Width; column++)
    {
        if (grid[row, column].IsBlocked)
        {
            continue outer;
        }

        if (grid[row, column].IsGoal)
        {
            break outer;
        }
    }
}
```

### Feature: Avoid chopping single trailing lambda [#1865](https://github.com/belav/csharpier/issues/1865)
When the last argument is a lambda with a block body, and the arguments up to and including the `=>` fit on one line, CSharpier now keeps them on the same line as the method name.
```c#
// input & expected output
logging.AddFile(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "server{0}.log"), o =>
{
    o.MaxRollingFiles = 1;
});

// 1.3.0
logging.AddFile(
    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "server{0}.log"),
    o =>
    {
        o.MaxRollingFiles = 1;
    }
);
```

### Feature: Keep the left side of a null-coalescing operator on the same line as the variable [#1913](https://github.com/belav/csharpier/issues/1913)
When an assignment or return containing `??` is too long, CSharpier now keeps the left value on the same line as the variable instead of breaking after the `=`.
```c#
// input & expected output
string baz = "qux"
    ?? throw new InvalidOperationException(
        "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Maecenas ultricies eros turpis. Cras diam libero, interdum id elementum ut, interdum sed justo."
    );

var confirmEmailUrl = linkGenerator.GetUriByName(
    context,
    confirmEmailEndpointName,
    routeValues____________________
) ?? fallback;

// 1.3.0
string baz =
    "qux"
    ?? throw new InvalidOperationException(
        "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Maecenas ultricies eros turpis. Cras diam libero, interdum id elementum ut, interdum sed justo."
    );

var confirmEmailUrl =
    linkGenerator.GetUriByName(context, confirmEmailEndpointName, routeValues____________________)
    ?? fallback;
```

### Feature: Support csharpier-ignore ranges in using directives [#1856](https://github.com/belav/csharpier/issues/1856)
Using directives within a `csharpier-ignore-start` and `csharpier-ignore-end` range are no longer sorted or formatted.
```c#
// input
using D;
using C;

// csharpier-ignore-start

using B;

using A;

// csharpier-ignore-end

// expected output
using C;
using D;

// csharpier-ignore-start

using B;

using A;

// csharpier-ignore-end

// 1.3.0
using A;
// csharpier-ignore-start

using B;
using C;
using D;

// csharpier-ignore-end
```

### Feature: Improve performance of CLI when passing in files/folders [#1893](https://github.com/belav/csharpier/pull/1893)
CSharpier now resolves ignore files and configuration files once per run instead of once for each path passed to it. This speeds up tools such as pre-commit hooks that pass a list of staged files.
```bash
# check every .cs file in the CSharpier repo passed as a list of files
dotnet csharpier check "@filelist.txt"

# 1.3.0 - about 60s
# 1.4.0 - about 1.7s
```

### Fix: False formatting validation failure with inconsistent whitespace in using directives [#1929](https://github.com/belav/csharpier/issues/1929)
CSharpier reported `Failed formatting validation` when a using directive contained extra whitespace.
```c#
// input
using System;
using  System.Diagnostics;
class C {}

// expected output
using System;
using System.Diagnostics;

class C { }
```

### Fix: Blank lines removed from csharpier-ignore methods that have attributes [#1925](https://github.com/belav/csharpier/issues/1925)
CSharpier was removing blank lines within a method that had an attribute and a `csharpier-ignore` comment.
```c#
// input & expected output
public class ClassName
{
    [SomeAttribute]
    // csharpier-ignore
    public void SomeMethodWithLines()
    {
        var someVariable = someLongValue____________________________________________ + someLongValue____________________________________________;

        return;
    }
}

// 1.3.0
public class ClassName
{
    [SomeAttribute]
    // csharpier-ignore
    public void SomeMethodWithLines()
    {
        var someVariable = someLongValue____________________________________________ + someLongValue____________________________________________;
        return;
    }
}
```

### Fix: Leading comment causes short invocation chain to break [#1921](https://github.com/belav/csharpier/issues/1921)
```c#
// input & expected output
// some comment
((int)Value.One).Should().Be(1);

// 1.3.0
// some comment
((int)Value.One)
    .Should()
    .Be(1);
```

### Fix: Leading comment causes `with` expression to break [#1882](https://github.com/belav/csharpier/issues/1882)
```c#
// input & expected output
// some comment
someRecord = someRecord with { Property = "Value" };

// 1.3.0
// some comment
someRecord = someRecord with
{
    Property = "Value",
};
```

### Fix: XmlFormatter fails under Native AOT [#1920](https://github.com/belav/csharpier/issues/1920)
`XmlFormatter` always serialized the AST, which uses reflection based JSON serialization. This threw an `InvalidOperationException` when CSharpier.Core was used in a Native AOT application. The AST is now only serialized when `IncludeAST` is set, the same as `CSharpFormatter`.
```c#
// threw an InvalidOperationException in 1.3.0 when published with <PublishAot>true</PublishAot>
Console.WriteLine(XmlFormatter.Format("<a><b/></a>").Code);
```

### Fix: XAML formatting inserts a line break between adjacent inline elements [#1912](https://github.com/belav/csharpier/issues/1912)
CSharpier no longer inserts a new line between adjacent elements unless there is already whitespace between them. Inserting whitespace changes the rendered text for elements such as a xaml `TextBlock`.
```xml
<!-- input -->
<TextBlock><Run>Sub</Run><Run>total</Run></TextBlock>
<TextBlock>
  <Run>Sub</Run><Run>total</Run>
</TextBlock>

<!-- expected output -->
<TextBlock><Run>Sub</Run><Run>total</Run></TextBlock>
<TextBlock><Run>Sub</Run><Run>total</Run></TextBlock>

<!-- 1.3.0 -->
<TextBlock>
  <Run>Sub</Run>
  <Run>total</Run>
</TextBlock>
<TextBlock>
  <Run>Sub</Run>
  <Run>total</Run>
</TextBlock>
```
CSharpier also respects `xml:space="preserve"` when using `ignore` whitespace handling. See [details](https://csharpier.com/docs/Configuration#xml-whitespace-sensitivity)

### Fix: Blank line after #endif is removed and then added back on the next run [#1908](https://github.com/belav/csharpier/issues/1908)
CSharpier was removing the blank line after an `#endif` that ended with an active member, and adding it back on the next format.
```c#
// input
class ClassName
{
#if SYMBOL
#else
    void MethodName1() { }

#endif
    void MethodName2() { }
}

// expected output
class ClassName
{
#if SYMBOL
#else
    void MethodName1() { }
#endif

    void MethodName2() { }
}

// 1.3.0
class ClassName
{
#if SYMBOL
#else
    void MethodName1() { }
#endif
    void MethodName2() { }
}
```

### Fix: Xml formatter inserts a blank line before a closing tag when the last children are a comment and text [#1905](https://github.com/belav/csharpier/issues/1905)
```xml
<!-- input & expected output -->
<NoWarn>
  <!-- comment -->
  CS1234;
</NoWarn>

<!-- 1.3.0 -->
<NoWarn>
  <!-- comment -->
  CS1234;

</NoWarn>
```

### Fix: Error when .gitignore contains the macOS `Icon[\r]` pattern [#1887](https://github.com/belav/csharpier/pull/1887)
The pattern used to ignore the `Icon\r` files that macOS creates in folders could not be parsed and caused CSharpier to fail. CSharpier now skips that line when reading a `.gitignore`.
```
# .gitignore where [\r] is a literal carriage return
Bin
Icon[\r]
Obj
```

### Fix: `dotnet csharpier` fails when CSharpier is installed globally [#1883](https://github.com/belav/csharpier/issues/1883)
The documentation has been updated to explain that a global install is run with `csharpier` instead of `dotnet csharpier`. This is a limitation of how dotnet runs global tools, see [dotnet/sdk#14626](https://github.com/dotnet/sdk/issues/14626).
```bash
dotnet tool install -g csharpier
csharpier --version
```

**Full Changelog**: https://github.com/belav/csharpier/compare/1.3.0...1.4.0
# 1.3.0
## Breaking Changes
### Change xml formatting to return error when it runs into syntax error so it is consistent with c# [#1854](https://github.com/belav/csharpier/pull/1854)
Previously CSharpier treated an invalid xml file as a warning instead of an error. This was inconsistent with how it treated c# files.  
Invalid c# or xml files are not treated as errors.  
The `--compilation-errors-as-warnings` argument has been renamed to `--syntax-errors-as-warnings` and can be used to return warnings instead of errors when encountering invalid files.

## What's Changed

### Feature: Configurable whitespace handling for xml [#1790](https://github.com/belav/csharpier/issues/1790)
CSharpier now supports two types of xml whitespace formatting strict or ignore.  
By default all xml except `xaml` or `axaml` is treated as strict whitespace. See [details](https://csharpier.com/docs/Configuration#xml-whitespace-sensitivity)

### Feature: Move closing bracket for xml elements to the same line. [#1598](https://github.com/belav/csharpier/issues/1598)
With strict xml whitespace handling, csharpier now keeps the closing bracket for an element on the same line instead of breaking it to a new line.
```xml
<!-- input & expected output -->
<ElementWithAttribute Attribute="AttributeValue__________________"
  >TextValue</ElementWithAttribute>

<!-- 1.2.6 -->
<ElementWithAttribute Attribute="AttributeValue__________________"
  >TextValue</ElementWithAttribute
>
```
### Feature: Support for csharpier-ignore with XML formatter [#1788](https://github.com/belav/csharpier/issues/1788)
CSharpier now supports `csharpier-ignore` in xml files. See [details](https://csharpier.com/docs/Ignore#xml)

### Feature: Add MSBuild transitive and multi-target support [#1833](https://github.com/belav/csharpier/issues/1833)
CSharpier.MSBuild can now work as a transitive dependency.

### Feature: allow checking formatting with cache [#1830](https://github.com/belav/csharpier/pull/1830)
The `csharpier check` command now supports a `--use-cache` option.

### Feature: remove dependency on Microsoft.AspNetCore.App [#1508](https://github.com/belav/csharpier/issues/1508)
Previously CSharpier required that Microsoft.AspNetCore.App be installed. CSharpier has been modified to use an HttpListener when it is run using `server` to remove the need for this dependency.

### Fix: csharpier-ignore comment removes linespaces before block [#1867](https://github.com/belav/csharpier/issues/1867)
CSharpier was removing blank lines before csharpier-ignore comments in some cases
```c#
// input and expected output
var x = 1;
    
// csharpier-ignore
var y=1;

/// 1.2.6
var x = 1;
// csharpier-ignore
var y=1;
```

### Fix: Inconsistent indentation for raw string literals. [#1857](https://github.com/belav/csharpier/issues/1857)
CSharpier was not consistently indenting raw string literals when they were inside of simple lambdas.
```c#
// input & expected output
CallMethod(() =>
{
    var someString = """
        SomeRawString
        """;
});

// 1.2.6
CallMethod(() =>
{
    var someString = """
    SomeRawString
    """;
});

```

### Fix: case of modifier reorder with leading trivia [#1855](https://github.com/belav/csharpier/pull/1855)
CSharpier was incorrectly reporting a syntax validation failure when it was reordering modifiers. This is now resolved.
```c#
// when this code is modified and the modifiers are reorderd it should not report a syntax validation failure.
public class ClassName
{
    // SomeComment
    override public int GetHashCode() => 0;
}
```

### Fix: Xml breaks final element when it contains mixed content [#1841](https://github.com/belav/csharpier/issues/1841)
CSharpier was breaking the end element in some cases when it should not be.
```xml
<!-- input & expected output -->
<HtmlTypeElement
  >Some long text to make things break <a href="http://url.com"
    >url.com</a> more text.</HtmlTypeElement>

<!-- 1.2.6 -->
<HtmlTypeElement
  >Some long text to make things break <a href="http://url.com"
    >url.com</a
  > more text.</HtmlTypeElement
>

```
### Fix: Unable to ignore csharpier formatting within case statement group [#1824](https://github.com/belav/csharpier/issues/1824)
CSharpier now supports `csharpier-ignore` comments within case statements.
```c#
switch (1)
{
    case 2:
        // csharpier-ignore
        var unformatted      = true;
        break;
}
```

### Fix: Incorrect formatting for simple lambda expression with comment [#1147](https://github.com/belav/csharpier/issues/1147)
CSharpier was indenting code for a simple lambda with a leading comment.
```c#
// input & expected output
this.Where___________________(
    // Comment
    x =>
    {
        return x;
    }
);

// 1.2.6
this.Where___________________(
    // Comment
    x =>
{
    return x;
});

```

### Fix: Ignores files it shouldn't ignore when negative patterns are used [#1803](https://github.com/belav/csharpier/issues/1803)
Fixed a couple more edgecases with CSharpier not handling negative ignore patterns the same way that git does

### Fix: Tolerate missing directories when formatting from stdin [#1848](https://github.com/belav/csharpier/pull/1848)
CSharpier was throwing a `DirectoryNotFoundException` if it were passed a path via `--stdin-path` with a directory that did not exist.

### Fix: Stop .gitignore walk at git worktree boundary [#1860](https://github.com/belav/csharpier/pull/1860)
When CSharpier walks up the target directory looking for `.gitignore` files it stops when encountering a `.git` directory. However in a git worktree there is no directory, `.git` is a file. This change ensures CSharpier stops when encountering a `.git` file so that CSharpier behaves the same in a worktree.

### perf: cache `IgnoreWithBasePath` [#1758](https://github.com/belav/csharpier/pull/1758)
### perf: fast comparison using `FullSpan` and source code [#1737](https://github.com/belav/csharpier/pull/1737)
### perf: optimise `SyntaxNodeComparer` [#1730](https://github.com/belav/csharpier/pull/1730)
### perf: set capacity of `List` in `MembersForcedLine` [#1709](https://github.com/belav/csharpier/pull/1709)
### perf: use `Stack.Peek` to reduce `Pop` and `Push` churn [#1708](https://github.com/belav/csharpier/pull/1708)
### perf: add `Doc.Null` check to `Argument` avoids `Concat` creation [#1706](https://github.com/belav/csharpier/pull/1706)
### perf: use overload for `Any( SyntaxTriviaList` to prevent allocations [#1703](https://github.com/belav/csharpier/pull/1703)


**Full Changelog**: https://github.com/belav/csharpier/compare/1.2.6...1.3.0
# 1.2.6
## What's Changed
### [Bug]: XML with DOCTYPE results in "invalid xml" warning [#1809](https://github.com/belav/csharpier/issues/1809)
CSharpier was not formatting xml that included a doctype and instead reporting that it was invalid xml.
```xml
<?xml version="1.0"?>
<!DOCTYPE staff SYSTEM "staff.dtd"[
    <!ENTITY ent1 "es">
]>
<staff></staff>
```
### [Bug]: Initializing a span using `stackalloc` leads to different formatting compared to `new` [#1808](https://github.com/belav/csharpier/issues/1808)
When initializing a spacn using stackalloc, it was not being formatting consistently with other code
```c#
// input & expected output
Span<int> metatable = new int[]
{
    00000000000000000000000001,
    00000000000000000000000002,
    00000000000000000000000003,
};

Span<int> metatable = stackalloc int[]
{
    00000000000000000000000001,
    00000000000000000000000002,
    00000000000000000000000003,
};

// 1.2.5
Span<int> metatable = new int[]
{
    00000000000000000000000001,
    00000000000000000000000002,
    00000000000000000000000003,
};

Span<int> metatable =
    stackalloc int[] {
        00000000000000000000000001,
        00000000000000000000000002,
        00000000000000000000000003,
    };

```
### [Bug]: Comments in otherwise empty object pattern disappear when formatting [#1804](https://github.com/belav/csharpier/issues/1804)
CSharpier was removing comments if they were the only content of an object pattern.
```c#
// input & expected output
var match = obj is {
    //Property: 123
};

// 1.2.5
var match = obj is { };
```

**Full Changelog**: https://github.com/belav/csharpier/compare/1.2.5...1.2.6
# 1.2.5
## What's Changed
### Performance issue when running CLI in project with pnpm on Windows [#1781](https://github.com/belav/csharpier/issues/1781)
**1.2.4 did not properly address this**

The code to determine if there is a version of CSharpier.MsBuild referenced that does not match the version of CSharpier being run has been optimized to not look in node_modules or .git. This significantly speeds things up in some setups.


**Full Changelog**: https://github.com/belav/csharpier/compare/1.2.4...1.2.5
# 1.2.4
## What's Changed
### Weird enter in closing when formatting XAML TextBlock [#1785](https://github.com/belav/csharpier/issues/1785)
CSharpier was breaking an end element to a new line when it did not need to.
```xml
<!-- input & expected output -->
<root>
  <TextBlock Foreground="DarkGray">
    I saw the sign. When I opened up my eyes, I saw the sign.
  </TextBlock>
  <TextBlock>
    I saw the sign. When I opened up my eyes, I saw the sign.
  </TextBlock>
</root>

<!-- 1.2.3 -->
<root>
  <TextBlock Foreground="DarkGray">
    I saw the sign. When I opened up my eyes, I saw the sign.
  </TextBlock
  >
  <TextBlock>
    I saw the sign. When I opened up my eyes, I saw the sign.
  </TextBlock>
</root>
```
### Order Modifiers (IDE0036) not formatting when code is preceded by a comment. [#1784](https://github.com/belav/csharpier/issues/1784)
When incorrectly ordered modifiers were preceded by a comment they were not being reordered. Thanks go to @TimothyMakkison for the contribution
```c#
// input & 1.2.3

// Comment
required public int Prop1 { get; set; }

// expected output
// Comment
public required int Prop1 { get; set; }
```
### Performance issue when running CLI in project with pnpm on Windows [#1781](https://github.com/belav/csharpier/issues/1781)
The code to determine if there is a version of CSharpier.MsBuild referenced that does not match the version of CSharpier being run has been optimized to not look in node_modules or .git. This significantly speeds things up in some setups.

**Full Changelog**: https://github.com/belav/csharpier/compare/1.2.3...1.2.4
# 1.2.3
## What's Changed
### Large directories ignored in .gitignore significantly impact performance. [#1776](https://github.com/belav/csharpier/issues/1776)
CSharpier was enumerating all files within all subdirectories and then determining if they should be formatted or not. That logic was optimized to only enumerate files in directories that are not ignored.

**Full Changelog**: https://github.com/belav/csharpier/compare/1.2.2...1.2.3
# 1.2.2
## What's Changed

### The null coalescing operator is grouped in an unexpected place [#1769](https://github.com/belav/csharpier/issues/1769)
Null coalescing is now consistently broken thanks to a contribution from @ogaken-1

```c#
// input & expected output
var x =
    someValue.SomeCall().SomeProperty.SomeProperty
    ?? someValue.SomeCall().SomeProperty.SomeProperty;

var x =
    someValue.SomeCall().SomeProperty?.SomeCall().SomeProperty
    ?? someValue.SomeCall().SomeProperty?.SomeCall().SomeProperty;

var x =
    someValue.SomeCall().A_______.B_______.C_______
    ?? someValue.SomeCall().A_______.B_______.C_______;

// 1.2.1
var x =
    someValue.SomeCall().SomeProperty.SomeProperty ?? someValue
        .SomeCall()
        .SomeProperty.SomeProperty;

var x =
    someValue.SomeCall().SomeProperty?.SomeCall().SomeProperty ?? someValue
        .SomeCall()
        .SomeProperty?.SomeCall()
        .SomeProperty;

var x =
    someValue.SomeCall().A_______.B_______.C_______ ?? someValue
        .SomeCall()
        .A_______.B_______.C_______;
```
### Xml formatter should not add a second line [#1760](https://github.com/belav/csharpier/issues/1760)
When formatting an xml file with a declaration and extra blank line was being added.
```xml
<!-- input & expected output -->
<?xml version="1.0" encoding="utf-8"?>

<Element />

<!-- 1.2.1 -->
<?xml version="1.0" encoding="utf-8"?>


<Element />
```

### Git ignore patterns do not work the same as git [#1759](https://github.com/belav/csharpier/issues/1759)
The handling of ignore patterns did not properly match how git handles them. The logic has been reworked and now has tests that compare it directly to git.

### Fix server crash when launched without console [#1774](https://github.com/belav/csharpier/pull/1774)
If a plugin launched `csharpier server` without a console it would crash. This has been resolved thanks to @rcdailey

**Full Changelog**: https://github.com/belav/csharpier/compare/1.2.1...1.2.2
# 1.2.1
## What's Changed
### Multiline comments are now formatted in a single line in XML format [#1747](https://github.com/belav/csharpier/issues/1747)
The 1.2.0 release was combining xml comments into a single line.
```xml
<!-- input & expected output -->
<Root>
  <!-- This is the first line comment-->
  <!-- This is the second line of my comment-->
</Root>

<!-- 1.2.0 -->
<Root>
  <!-- This is the first line comment--><!-- This is the second line of my comment-->
</Root>
```

**Full Changelog**: https://github.com/belav/csharpier/compare/1.2.0...1.2.1
# 1.2.0
## What's Changed
### Custom XML Parser [#1679](https://github.com/belav/csharpier/pull/1679)
CSharpier now has a custom xml parser. `XmlDocument` and `XDocument` do not provide the original white space or the original attribute values from the file that was parsed which blocked the ability to implement supporting keeping empty new lines and not automatically encoding attributes.
### Support for keeping empty lines in xml files [#1599](https://github.com/belav/csharpier/issues/1599)
CSharpier now supports keeping a single empty line between elements in xml files. It will remove any initial or trailing empty lines.
```xml
<!-- input -->
<Root>

  <Element />


  <Element />

</Root>

<!-- expected output -->
<Root>
  <Element />

  <Element />
</Root>

<!-- 1.1.2 -->
<Root>
  <Element />
  <Element />
</Root>
```
### Xml - don't automatically encode attribute values [#1610](https://github.com/belav/csharpier/issues/1610)
CSharpier will no longer encode attribute values. It will leave them encoded if they are supplied that way.
```xml
<!-- input & expected output -->
<Target Name="Transform" BeforeTargets="Build">
  <Message Importance="high" Text="@(MyItems->'MyItems has %(Identity)', ', ')" />
</Target>

<!-- 1.1.2 -->
<Target Name="Transform" BeforeTargets="Build">
  <Message Importance="high" Text="@(MyItems-&gt;'MyItems has %(Identity)', ', ')" />
</Target>
```
### Add option to all integrations to report incorrect formatting as a warning instead of error [#1687](https://github.com/belav/csharpier/issues/1687)

### Formatting "using" import split on multiple lines requires formatting it twice to get the expected result [#1698](https://github.com/belav/csharpier/issues/1698)
When a using contained a newline before the namespace it was not being sorted properly.
```c#
// input
using System.Net;
using
    SomeProject.Bar;
using Microsoft.Extensions.Logging;

// expected output
using System.Net;
using Microsoft.Extensions.Logging;
using SomeProject.Bar;

// 1.1.2
using System.Net;
using SomeProject.Bar;
using Microsoft.Extensions.Logging;
```

### An empty line is inserted in lambda [#1694](https://github.com/belav/csharpier/issues/1694)
CSharpier was inserting an extra blank line in some situations with a lambda and a collection expression
```c#
// input & expected output
CallMethod(
    (parameter1, parameter2) =>
        [
            LongValue________________________________________________,
            LongValue________________________________________________,
        ]
);

// 1.1.2
CallMethod(
    (parameter1, parameter2) =>

        [
            LongValue________________________________________________,
            LongValue________________________________________________,
        ]
);
```

### Indent .ThenInclude() for clearer navigation hierarchy in EF Core queries [#1602](https://github.com/belav/csharpier/issues/1602)
CSharpier now treats `.ThenInclude` as a special case to improve formatting of EF queries
```c#
// input & expected output
websiteQueryable = websiteQueryable
    .Include(o => o.Categories)
    .Include(o => o.Categories)
        .ThenInclude(c => c.Products)
    .Include(o => o.Categories)
        .ThenInclude(c => c.RuleManager)
            .ThenInclude(rm => rm.RuleClauses)
    .Include(o => o.Categories)
        .ThenInclude(c => c.RuleManager)
            .ThenInclude(rm => rm.RuleClauses)
                .ThenInclude(rc => rc.RuleTypeOption);

// 1.1.2
websiteQueryable = websiteQueryable
    .Include(o => o.Categories)
    .Include(o => o.Categories)
    .ThenInclude(c => c.Products)
    .Include(o => o.Categories)
    .ThenInclude(c => c.RuleManager)
    .ThenInclude(rm => rm.RuleClauses)
    .Include(o => o.Categories)
    .ThenInclude(c => c.RuleManager)
    .ThenInclude(rm => rm.RuleClauses)
    .ThenInclude(rc => rc.RuleTypeOption);

```
### Inconsistent indentation between `is` and other operators [#1601](https://github.com/belav/csharpier/issues/1601)
Pattern operators were being indented inconsistently with other operators. The formatting is now more consistent
```c#
// input & expected output
var b2 = (
    System.Environment.SpecialFolder.AdminTools
    is System.Environment.SpecialFolder.AdminTools
        or System.Environment.SpecialFolder.AdminTools
        or System.Environment.SpecialFolder.AdminTools
);

var b2 =
    System.Environment.SpecialFolder.AdminTools
    is System.Environment.SpecialFolder.AdminTools
        or System.Environment.SpecialFolder.AdminTools
        or System.Environment.SpecialFolder.AdminTools;

var b2 =
    someLongValue____________________________________________
    == someOtherLongValue______________________________
        + someOtherLongValue______________________________;

var b2 = (
    someLongValue____________________________________________
    == someOtherLongValue______________________________
        + someOtherLongValue______________________________
);

// 1.1.2
var b2 = (
    System.Environment.SpecialFolder.AdminTools
        is System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools
);

var b2 =
    System.Environment.SpecialFolder.AdminTools
        is System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools;

var b2 =
    someLongValue____________________________________________
    == someOtherLongValue______________________________
        + someOtherLongValue______________________________;

var b2 = (
    someLongValue____________________________________________
    == someOtherLongValue______________________________
        + someOtherLongValue______________________________
);

```
### Error when formatting with an indent size <= 0 [#1741](https://github.com/belav/csharpier/pull/1741)
Previously csharpier would attempt to format code when indent size was set to 0. This was not intentional and had a number of bugs. CSharpier now error out when encountering an indent size of 0

### Fix condition causing FirstTargetFramework build property erasure [#1696](https://github.com/belav/csharpier/pull/1696)
In some situations CSharpier.Msbuild was running into a build failure.

**Full Changelog**: https://github.com/belav/csharpier/compare/1.1.2...1.2.0
# 1.1.2
## What's Changed
### Inconsistencies with null-coalescing wrapping on method chains [#1573](https://github.com/belav/csharpier/issues/1573)
On longer method chains, depending on the exact chain a null coalescing expression wouldn't always be preceded by a new line.

```c#
// input & expected output
var x =
    someValue
        .Property.CallLongMethod_____________________________________()
        .CallMethod__________()
    ?? throw new Exception();

var x =
    someValue
        .Property.CallLongMethod_____________________________________()
        .CallLongMethod___________________________________________________()
    ?? throw new Exception();

// 1.1.1
var x =
    someValue
        .Property.CallLongMethod_____________________________________()
        .CallMethod__________() ?? throw new Exception();

var x =
    someValue
        .Property.CallLongMethod_____________________________________()
        .CallLongMethod___________________________________________________()
    ?? throw new Exception();
```

**Full Changelog**: https://github.com/belav/csharpier/compare/1.1.1...1.1.2
# 1.1.1
## What's Changed
### Unhandled exception: System.ArgumentOutOfRangeException: startIndex cannot be larger than length of string. (Parameter 'startIndex') [#1673](https://github.com/belav/csharpier/issues/1673)
CSharpier was throwing an exception when formating a directory contained a file without an extension.

**Full Changelog**: https://github.com/belav/csharpier/compare/1.1.1...1.1.1
# 1.1.0
## What's Changed
### .gitignore from parent folders impacts formatting of children [#1627](https://github.com/belav/csharpier/issues/1627)
CSharpier will no longer consider `.gitignore` files located above the root of the current git repository.
### Changes to stdin formatting  [#288](https://github.com/belav/csharpier/issues/288) [#1657](https://github.com/belav/csharpier/issues/1657)
There is a new option `--stdin-filepath` that is used to specify the filepath CSharpier should use for resolving options and ignore files. \
When no path is specified via `stdin-path`
  - No ignore files are considered.
  - The current directory is considered when locating options
  - The file is assumed to be c# unless the first non-whitespace character is `<` in which case it is assumed to be xml.
### Support for C# 14 and .NET 10 [#1654](https://github.com/belav/csharpier/issues/1654) [#1646](https://github.com/belav/csharpier/issues/1646)
Changes were required to support the following
- Extension Declarations
- File level directives in file based C# Apps 
### Support --ignore-path CLI option [#1585](https://github.com/belav/csharpier/issues/1585)
It is now possible to specify the path to an ignore file
```bash
dotnet csharpier format . --ignore-path .config/.csharpierignore
```
### Format xaml and slnx by default [#1628](https://github.com/belav/csharpier/issues/1628) [#1604](https://github.com/belav/csharpier/issues/1604)
CSharpier now formats `xaml` and `slnx` by default without the need for configuration changes.
### XML formatting is not taking into account EOL configuration on multiline comments [#1660](https://github.com/belav/csharpier/issues/1660)
When formatting the following XML, CSharpier would always use the system system default for ending lines within the comment instead of the respecting the configured EOL setting.
```xml
<Element>
  <!--
  Comment with EOL
  -->
</Element>
```

### Error when no read access to intermediate containing folder [#1656](https://github.com/belav/csharpier/issues/1656)
In the case that CSharpier had access to a sub directory but not the parent of that sub directory, it was failing with an exception. That has been resolved.
### Misleading message after "csharpier check" [#1645](https://github.com/belav/csharpier/issues/1645)
Previously the `format` and `check` commands both used the same output message. The `check` command now correctly reports that it checked files and did not format them. 
```bash
# 1.0.3
dotnet csharpier check .
Formatted 13226 files in 21986ms.

# 1.1.0
dotnet csharpier check .
Checked 13226 files in 21986ms.
```
### Multiline collection expressions should not be indented [#1635](https://github.com/belav/csharpier/issues/1635)
CSharpier now formats collection expressions consistently when they are in a property
```c#
// input & expected output
public class ClassName
{
    public SomeObject LongValue = new
    {
        One = "One",
        Two = "Two",
        ThreeThreeThree = "ThreeThreeThree",
    };

    public SomeObject LongValue { get; } = new
    {
        One = "One",
        Two = "Two",
        ThreeThreeThree = "ThreeThreeThree",
    };
}

// 1.0.3
public class ClassName
{
    public SomeObject LongValue = new
    {
        One = "One",
        Two = "Two",
        ThreeThreeThree = "ThreeThreeThree",
    };

    public SomeObject LongValue { get; } =
        new
        {
            One = "One",
            Two = "Two",
            ThreeThreeThree = "ThreeThreeThree",
        };
}

```

### .editorconfig is not considered, when its part of the .gitignore [#1582](https://github.com/belav/csharpier/issues/1582)
Previously if an `.editorconfig` was in the `.gitignore` it would not be considered when determining the configuration options for formatting a given file. That behavior has been changed so it will be considered.

**Full Changelog**: https://github.com/belav/csharpier/compare/1.0.3...1.1.0
# 1.0.3
## What's Changed
### Switch block case with conditionals adding newlines [#1630](https://github.com/belav/csharpier/issues/1630)
Switch blocks were breaking on conditions within patterns.
```c#
// input and expected output
switch ("")
{
    case "" or "":
        break;
}

// 1.0.2
switch ("")
{
    case ""
    or "":
        break;
}
```
### switch expression formatting adds odd newlines [#1620](https://github.com/belav/csharpier/issues/1620)
CSharpier was breaking after a discard with a when, resulting in extra new lines
```c#
// input and expected output
_ = someValue switch
{
    _ when KeepWhenWithDiscard() => "",
    _ when KeepWhenWithDiscard_________________(
            SomeObject_______________________________________________
        ) => "",
    _ when KeepWhenWithDiscard_________________(
            SomeObject_______________________________________________
        ) => "LongString_____________________________________________________________________",
};

// 1.0.2
_ = someValue switch
{
    _ when KeepWhenWithDiscard() => "",
    _
        when KeepWhenWithDiscard_________________(
            SomeObject_______________________________________________
        ) => "",
    _
        when KeepWhenWithDiscard_________________(
            SomeObject_______________________________________________
        ) => "LongString_____________________________________________________________________",
};

```
### multi-line raw string in linq query causes a subsequent linq query to be printed on one line [#1617](https://github.com/belav/csharpier/issues/1617)
If a query syntax linq expression contained a raw string, it could result in method invocations not breaking.
```c#
// input and expected output
(
    from x in SomeMethod()
    select """
        someString
        """
)
    .CallMethod_____________________________________________()
    .CallMethod_____________________________________________();

// 1.0.2
(
    from x in SomeMethod()
    select """
        someString
        """
).CallMethod_____________________________________________().CallMethod_____________________________________________();

```

**Full Changelog**: https://github.com/belav/csharpier/compare/1.0.2...1.0.3
# 1.0.2
## What's Changed
### Performance issues when supporting .gitignore. [#1588](https://github.com/belav/csharpier/issues/1588)
CSharpier was using a naive algorithm for parsing and evaluating gitignore rules that caused significant perfomance issues. @kevinboss reworked the implementation to drastically increate performance.
### Exclude `bin/` and `obj/` directory content from xml formatting [#1600](https://github.com/belav/csharpier/issues/1600)
CSharpier now excludes all files in `bin/` and `obj/` by default.
### Error on syntactically valid conditional with `is` [#1612](https://github.com/belav/csharpier/issues/1612)
The following c# is valid and compiles with `9.0.300+`. CSharpier was updated to properly parse it.
```c#
var x = y is y ? [] : z ?? [];
```
### Xml formatting with comments in text element inserts extra new lines [#1607](https://github.com/belav/csharpier/issues/1607)
CSharpier has some issues with formatting text that contained xml comments. That has been improved.

Input & expected output
```xml
<NoWarn>
  CA1031; <!-- Since this is not a library project, catching general exceptions is OK -->
  IDE0005; <!-- Allow unused usings -->
</NoWarn>
```
1.0.1
```xml
<NoWarn
    >
      CA1031;
    <!-- Since this is not a library project, catching general exceptions is OK -->

    
      IDE0005;
    <!-- Allow unused usings -->
</NoWarn>

```

### Inconsistent formatting of single-line lambda expressions [#1594](https://github.com/belav/csharpier/issues/1594)
CSharpier `1.0.0` introduced a regression that caused the following formatting. This is now working as expected.
```c#
// input & expected output
        CallMethod(() => CallAnotherMethod______________________________________________________());
        CallMethod(() =>
            CallAnotherMethod______________________________________________________1()
        );
        CallMethod(() =>
            CallAnotherMethod______________________________________________________12()
        );
        CallMethod(() =>
            CallAnotherMethod______________________________________________________123()
        );

// 1.0.0
        CallMethod(() => CallAnotherMethod______________________________________________________());
        CallMethod(() => CallAnotherMethod______________________________________________________1()
        );
        CallMethod(() => CallAnotherMethod______________________________________________________12()
        );
        CallMethod(() =>
            CallAnotherMethod______________________________________________________123()
        );
```

**Full Changelog**: https://github.com/belav/csharpier/compare/1.0.1...1.0.2
# 1.0.1
## What's Changed
### CSharpier's support for .gitignore is causing performance issues [#1584](https://github.com/belav/csharpier/issues/1584)
The support for `.gitignore` has some major performance problems when there are a large number of `.gitignore` files and/or ignore rules. The feature has been disabled for now until it can be fixed.
### CSharpier.MsBuild issues [#1586](https://github.com/belav/csharpier/issues/1586)
CSharpier.MsBuild was not properly logging errors when performing a formatting check. This would result in the build passing when files were not formatted. \
Setting `CSharpier_LogLevel` was passing an invalid parameter of `--loglevel` to CSharpier, resulting in a build failure


**Full Changelog**: https://github.com/belav/csharpier/compare/1.0.0...1.0.1
# 1.0.0
## Major Changes
### Support for formatting XML [#819](https://github.com/belav/csharpier/issues/819)
CSharpier now formats xml files by default. It will try to format ".csproj", ".props", ".targets", ".xml", ".config" as if they were xml. \
If a file is not valid xml it will be treated as a warning. \
The default indent size is `2` instead of `4`

### Performance Improvements
@TimothyMakkison put a lot of effort into improving the performance of CSharpier. These benchmark numbers show drastic improvement for both speed and memory usage.

Baseline
```
| Method                        | Mean     | Error   | StdDev  | Median   | Gen0       | Gen1      | Gen2      | Allocated |
|------------------------------ |---------:|--------:|--------:|---------:|-----------:|----------:|----------:|----------:|
| Default_CodeFormatter_Tests   | 233.3 ms | 4.63 ms | 8.23 ms | 229.7 ms | 11000.0000 | 4000.0000 | 1000.0000 | 101.41 MB |
| Default_CodeFormatter_Complex | 433.7 ms | 8.53 ms | 7.56 ms | 433.4 ms | 20000.0000 | 5000.0000 | 1000.0000 | 182.44 MB |
```

After Improvements
```
| Method                        | Mean      | Error    | StdDev   | Gen0      | Gen1      | Allocated |
|------------------------------ |----------:|---------:|---------:|----------:|----------:|----------:|
| Default_CodeFormatter_Tests   |  64.72 ms | 0.548 ms | 0.512 ms | 1666.6667 | 1000.0000 |  18.33 MB |
| Default_CodeFormatter_Complex | 137.83 ms | 2.730 ms | 4.708 ms | 3000.0000 | 1000.0000 |  30.78 MB |

```
## Breaking Changes
### ConfigurationFile - rename TabWidth to IndentSize [#1377](https://github.com/belav/csharpier/issues/1377)
In order to get consistency between an `.editorconfig` and `.csharpierconfig` the option `TabWidth` has been renamed to `IndentSize`. This is also a more accurate name considering by default indentation is done with spaces and not tabs.
### Rework the CLI to use commands and arguments. [#1321](https://github.com/belav/csharpier/issues/1321)
The CLI has been reworked to use commands. This helps make it clear which arguments apply to which commands. The two common commands are below, see https://csharpier.com/docs/CLI for more details.
```
dotnet csharpier format .
dotnet csharpier check .
```
### Changing the tool command to csharpier. Changing the assembly/exe to CSharpier [#1418](https://github.com/belav/csharpier/pull/1418)
Prior to `1.0.0` the tool command was `dotnet-csharpier` and assembly/exe were named `dotnet_csharpier`. 
The tool command name was changed to just `csharpier`
- Running a local tool remains the same `dotnet csharpier --version`
- Running a global tool is changed to `csharpier --version`

The assembly/exe names have changed to just `CSharpier`

### Support for ignoring files via a .gitignore [#631](https://github.com/belav/csharpier/issues/631)
CSharpier now works as follows when determining if a file should be ignored.

- .gitignore files are considered when determining if a file will be ignored. A .gitignore file at the same level as a given file will take priority over a .gitignore file above it in the directory tree.
- If a .csharpierignore file is present at the same level or anywhere above the given file in the tree and it contains a pattern for a given file, that will take priority.
- The patterns within .csharpierignore work the same as a .gitignore, with patterns lower in the file taking priority over patterns above
- CSharpier does not currently look further up the directory tree for additional .csharpierignore files if it finds one. But it does look for .gitignore files. If there is demand this could be added later.
## What's Changed
### Add logging format argument and support for msbuild logs [#1517](https://github.com/belav/csharpier/pull/1517)
CSharpier now supports a `--log-format` argument. By default it will log with a console format. \
With `--log-format MsBuild` CSharpier will produce logs in a format that allow jumping to files in the VisualStudio error list.

Thanks go to @moormaster for the contribution
### Allow passing an `.editorconfig` file path into `--config-path` [#1456](https://github.com/belav/csharpier/issues/1456)
CSharpier now supports passing a path to an `.editorconfig` file when using the `--config-path` argument.
### Always ignore any files in .git folder [#1438](https://github.com/belav/csharpier/pull/1438)
CSharpier will now ignore any files that are in a `.git` folder. Previously if the `.git` folder happened to contain an invalid c# file CSharpier would attempt to format it and report an error.
### Avoid excessive file system watches for --server [#1465](https://github.com/belav/csharpier/pull/1465)
When CSharpier server was started, it would create file watches for all of the files within the directory the tool existed in. This can lead to some systems running out of the ability to monitor more files.

CSharpier server now uses a temporary empty content root to avoid creating all file watches.

Thanks go to @chklauser for the contribution
### Smarter EditorConfig parsing [#1228](https://github.com/belav/csharpier/issues/1228)
Previously CSharpier was eagerly loading all `.editorconfig` files within a directory that it was asked to format. It now lazy loads them in a way that is performant and avoids loading and parsing editorconfigs that aren't needed. 
### Extra blank line before local scope block in global statement [#1566](https://github.com/belav/csharpier/issues/1566)
```c#
// input & expected output
int x = 1;

{
    int x = 2;
}

// 0.30.6
int x = 1;


{
    int x = 2;
}
```
### Inconsistent indentation for parenthesis expression [#1562](https://github.com/belav/csharpier/issues/1562)
A statement being surrounded by parentheses affected the indentation in an inconsistent way.
```c#
// input & expected output
var b2 = 
    System.Environment.SpecialFolder.AdminTools
        is System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools;

var b2 = (
    System.Environment.SpecialFolder.AdminTools
        is System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools
);

// 0.30.6
var b2 =
    System.Environment.SpecialFolder.AdminTools
        is System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools
            or System.Environment.SpecialFolder.AdminTools;

var b2 = (
    System.Environment.SpecialFolder.AdminTools
    is System.Environment.SpecialFolder.AdminTools
        or System.Environment.SpecialFolder.AdminTools
        or System.Environment.SpecialFolder.AdminTools
);

```
### Attribute on property accessor causes unnecessary newlines in formatting [#1558](https://github.com/belav/csharpier/issues/1558)
The logic around when to break properties with attributes has been adjusted. See the example for more details
```c#
public class ClassName
{
    [Obsolete]
    public string Property { [Obsolete] get; [Obsolete] set; }

    public int ShortProperty { get; [SomeAttribute] init; } = 20;

    public int CommandTimeout
    {
        get;
        [SomeAttribute]
        [SomeOtherAttribute]
        set;
    }

    public int CommandTimeout
    {
        [SomeAttribute(someValue)]
        get;
    }
}
```
### Fluent multiline with comment re-formats incorrectly. [#1556](https://github.com/belav/csharpier/issues/1556)
When a single method in a fluent chain was commented out, csharpier would try to collapse the chain to a single line.
```c#
// input & expected output
builder
    .CallMethod()
    .CallMethod()
    .CallMethod()
    //.CallMethod()
;

// 0.30.6
builder.CallMethod().CallMethod().CallMethod()
//.CallMethod()
;

```
### Comments on an invocation chain that began with a generic where breaking when they should not [#1555](https://github.com/belav/csharpier/issues/1555)
In some cases CSharpier was breaking an invocation chain when it should not.
```c#
// input & expected output

// CommentOnGenericDoesNotBreakChain
SomeObject<SomeThing>.SomeProperty.SomeOtherProperty = 1;

// CommentOnGenericDoesNotBreakChain
SomeObject<SomeThing>.SomeProperty.CallMethod();

// 0.30.6

// CommentOnGenericDoesNotBreakChain
SomeObject<SomeThing>
    .SomeProperty
    .SomeOtherProperty = 1;

// CommentOnGenericDoesNotBreakChain
SomeObject<SomeThing>.SomeProperty.CallMethod();

```
### Comment in line before attribute causes unexpected line break after attribute [#1553](https://github.com/belav/csharpier/issues/1553)
CSharpier was breaking and indenting a parameter when it had a comment
```c#
// input & expected output
    public void SomeMethod(
        // Some Comment does not indent parameter
        [SomeAttribute] string someParameter
    ) { }

// 0.30.6
    public void SomeMethod(
        // Some Comment does not indent parameter
        [SomeAttribute]
            string someParameter
    ) { }
```
### Huge oneliner with switch expression followed my method invocations  [#1546](https://github.com/belav/csharpier/issues/1546)
CSharpier was keeping a method chain on a single line if it was invoked on a switch expression within parentheses.
```c#
// input & expected output
(
    someValue switch
    {
        someValue => 1,
        _ => 2,
    }
)
    .SomeLongMethodCall______________________________()
    .SomeLongMethodCall______________________________()
    .SomeLongMethodCall______________________________();

// 0.30.6
(
    someValue switch
    {
        someValue => 1,
        _ => 2,
    }
).SomeLongMethodCall______________________________().SomeLongMethodCall______________________________().SomeLongMethodCall______________________________();

```
### Inconsistent Formatting of Single Parameter Lambda Expressions [#1522](https://github.com/belav/csharpier/issues/1522)
CSharpier was not formatting all lambda expressions consistently when they were the single argument to a method call.
```c#
// input & expected output
CallMethod(() =>
    CallOtherMethod___________________________________________________________()
);

CallMethod(() =>
    CallLongMethod_________________________________()
        .ThenAnotherMethod_____________________________________()
);

// 0.30.6
CallMethod(() =>
    CallOtherMethod___________________________________________________________()
);

CallMethod(
    () =>
        CallLongMethod_________________________________()
            .ThenAnotherMethod_____________________________________()
);
```

### Empty lines after XmlComments should be removed [#1521](https://github.com/belav/csharpier/issues/1521)
When a member has documentation comments, any empty lines after those comments and before the member are now removed.
```c#
// input
    /// <summary>Remove the lines after the summary</summary>

    public bool SomeField1;

// output
    /// <summary>Remove the lines after the summary</summary>
    public bool SomeField1;
```
### CSharpier always includes indentation whitespace on non-content lines [#1455](https://github.com/belav/csharpier/issues/1455)
CSharpier was indenting the final non-content line within a raw string. It now leaves them dedented to keep it consistent with other non-content lines.
```c#
MakeSureBothNonContentLinesHereStayTrimmed(
    $"""


    """
);
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.30.6...1.0.0
# 0.30.6
## What's Changed
### Trailing comma is placed on new line if last enum value is followed by a comment [#1429](https://github.com/belav/csharpier/issues/1429)
```c#
// input
enum MyEnum
{
    First,
    Second // the second value
}

// 0.30.5
enum MyEnum
{
    First,
    Second // the second value
    ,
}

// 0.30.6
enum MyEnum
{
    First,
    Second, // the second value
}
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.30.5...0.30.6
# 0.30.5
## What's Changed
### Extra blank line added to file each time csharpier runs on this file [#1426](https://github.com/belav/csharpier/issues/1426)
When a file ended in a comment and that comment had multiple blank lines before it, a new blank line was being added each time it was formatted.
// input
```c#
// input
namespace MyCompany.MyNamespace;


// Comment block

// 0.30.4
namespace MyCompany.MyNamespace;



// Comment block

// 0.30.5
namespace MyCompany.MyNamespace;

// Comment block

**Full Changelog**: https://github.com/belav/csharpier/compare/0.30.4...0.30.5
# 0.30.4
## What's Changed
### Formatting deletes `unsafe` modifier [#1416](https://github.com/belav/csharpier/issues/1416)
Formatting a using directive with an unsafe modifier resulted in the lose of the unsafe keyword
```c#
// input & expected output
using unsafe NvapiQueryInterface = delegate* unmanaged[Cdecl]<uint, nint>;

// 0.30.3
using NvapiQueryInterface = delegate* unmanaged[Cdecl]<uint, nint>;
```
### CSharpier keeps adding a newline every time a file is formatted [#1408](https://github.com/belav/csharpier/issues/1408)
In some cases if a file ended with a comment, CSharpier would add a new extra blank line above the comment each time it formatted the file
```c#
// input & expected outpet
using System;

namespace MyCompany.MyNamespace;

// Comment block

// 0.30.3
using System;

namespace MyCompany.MyNamespace;


// Comment block
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.30.3...0.30.4
# 0.30.3
## What's Changed
### CSharpier.MsBuild doesn't fail the github action anymore [#1357](https://github.com/belav/csharpier/issues/1357)
The changes for [1311](https://github.com/belav/csharpier/pull/1311) caused CSharpier.MsBuild to not report unformatted files as errors on linux.

Thanks go to @PetSerAl for the fix

**Full Changelog**: https://github.com/belav/csharpier/compare/0.30.2...0.30.3
# 0.30.2
## What's Changed
### CSharpier.MsBuild now uses DOTNET_HOST_PATH instead of just dotnet [#1387](https://github.com/belav/csharpier/pull/1387)
Use current dotnet binary from DOTNET_HOST_PATH instead of just dotnet.
- Global (in PATH) may not exist (when used Binaries, but not Installers).
- Global can have different runtime version.
- Consistent with outer tools (csc for example).
https://github.com/dotnet/roslyn/blob/324fd25331c969cd742ba68eee09ffd4b6fd29e3/src/Compilers/Shared/RuntimeHostInfo.cs#L61-L64
- It is documented to be used for that purpose.
https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-environment-variables#dotnet_host_path

### Collection expression inside a dictionary adds unexpected new line [#1390](https://github.com/belav/csharpier/issues/1390)
```c#
// input & expected output
Dictionary<string, string[]> dictionary = new()
{
    {
        "Key",
        [
            "SomeValue__________________________________________",
            "SomeValue__________________________________________",
        ]
    },
};

// 0.30.1
Dictionary<string, string[]> dictionary = new()
{
    {
        "Key",

        [
            "SomeValue__________________________________________",
            "SomeValue__________________________________________",
        ]
    },
};
```
### Failed syntax tree validation reported when trailing comma added before a trailing comment [#1388](https://github.com/belav/csharpier/issues/1388)
With the following code, CSharpier will add a trailing comma before the trailing comment.  
CSharpier's syntax tree validation was incorrectly reporting this as a failure.
```c#
// input
var someObject = new SomeObject()
{
    Property1 = 1,
    Property2 = 2 // Trailing Comment
};

// output
var someObject = new SomeObject()
{
    Property1 = 1,
    Property2 = 2, // Trailing Comment
};
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.30.1...0.30.2
# 0.30.1
## What's Changed
Revert tool command back to `dotnet-csharpier`, it was supposed to be changed to `csharpier` for 1.0.0

# 0.30.0
## Breaking Changes
The CSharpier dotnet tool no longer supports net6 & net7.
## What's Changed
### Support C# 13 & dotnet 9. [#1318](https://github.com/belav/csharpier/issues/1318)
CSharpier now supports dotnet 9 along with formatting all C# 13 language features.
### Inconsistent Formatting for new() Operator Compared to Explicit Object Constructors [#1364](https://github.com/belav/csharpier/issues/1364)
Implicit and explicit object initialization with constructors was not formatted consistently
```c#
// input & expected output
SomeObject someObject = new(
    someLongParameter___________________,
    someLongParameter___________________
)
{
    Property = longValue_______________________________________________________________________,
};

SomeObject someObject = new SomeObject(
    someLongParameter___________________,
    someLongParameter___________________
)
{
    Property = longValue_______________________________________________________________________,
};

// 0.29.2
SomeObject someObject =
    new(someLongParameter___________________, someLongParameter___________________)
    {
        Property = longValue_______________________________________________________________________,
    };

SomeObject someObject = new SomeObject(
    someLongParameter___________________,
    someLongParameter___________________
)
{
    Property = longValue_______________________________________________________________________,
};

```
### Adds additional space before each member access in verbatim interpolated multiline string [#1358](https://github.com/belav/csharpier/issues/1358)
When an interpolated verbatim string contained line breaks, the code within the interpolations would contain extra spaces.
```c#
// input & expected output
var someStringWithLineBreakAndLongValue =
    $@"
{someValue.GetValue().Name} someLongText________________________________________________________________";

// 0.29.2
var someStringWithLineBreakAndLongValue =
    $@"
        {someValue .GetValue() .Name} someLongText________________________________________________________________";
```

### Inserting trailing comma with trailing comment causes problems. [#1354](https://github.com/belav/csharpier/issues/1354)
CSharpier would insert a trailing comma after a trailing comment and format the end result poorly.
```c#
// input
var someObject = new SomeObject()
{
    Property1 = 1,
    Property2 = 2 // Trailing Comment
};

// 0.29.2
var someObject = new SomeObject()
{
    Property1 = 1,
    Property2 =
        2 // Trailing Comment
    ,
};

// 0.30.0
var someObject = new SomeObject()
{
    Property1 = 1,
    Property2 = 2, // Trailing Comment
};
```

### Double line break before collection expression in field [#1351](https://github.com/belav/csharpier/issues/1351)
CSharpier was inserting an extra line break on a long field name followed by a collection expression to initialize it.
```c#
// input & expected output
class ClassName
{
    public SomeType[] LongName____________________________________________________________________________ =
    [
        someLongValue___________________________________________________,
        someLongValue___________________________________________________,
    ];
}

// 0.29.2
class ClassName
{
    public SomeType[] LongName____________________________________________________________________________ =

        [
            someLongValue___________________________________________________,
            someLongValue___________________________________________________,
        ];
}

```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.29.2...0.30.0
# 0.29.2
## What's Changed
### Comments don't follow tabs indent style [#1343](https://github.com/belav/csharpier/issues/1343)
Prior to `0.29.2` CSharpier was converting any tabs within the block of a multiline comment to spaces.
```c#
public void SomeFunction()
{
	/*
	The following line is an example with an indent:
		This line is indented by one tab. (prior to 0.29.2 this would end up as a tab followed by 4 spaces)
	*/
	/*
	The following line is an example with an indent:
		This line is indented by 4 spaces but will be converted to 1 tab (prior to 0.29.2 this would end up as a tab followed by 4 spaces)
	*/
	/*
	The following line is an example with an indent:
	   This line is indented by 3 spaces but will be left as 3 spaces
	*/
}
```
### `csharpier-ignore-start` now supported in object initializers [#1342](https://github.com/belav/csharpier/issues/1342)
```c#
// input & expected output
return new SomeClass
{
    // csharpier-ignore-start
    SomeProperty =     someValue,
    SomeProperty2 =     someValue
    // csharpier-ignore-end
};

// 0.29.1
return new SomeClass
{
    // csharpier-ignore-start
    SomeProperty = someValue,
    SomeProperty2 = someValue
    // csharpier-ignore-end
};

```
### Fixed extra new line between cast and collection expression. [#1334](https://github.com/belav/csharpier/issues/1334)
```c#
// input & expected output
CallMethod(
    (string[])
        [
            longerValue_____________________________________________,
            longerValue_____________________________________________,
        ]
);

// 0.29.1
CallMethod(
    (string[])

        [
            longerValue_____________________________________________,
            longerValue_____________________________________________,
        ]
);

```

### Support custom extensions in .editorconfig [#1273](https://github.com/belav/csharpier/issues/1273)
As of `0.29.0` CSharpier could format non-standard file extensions, but only if configured in the `csharpierrc` file. This is now supported with an `.editorconfig`

```ini
[*.cst]
csharpier_formatter = csharp
indent_style = space
indent_size = 2
max_line_length = 80
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.29.1...0.29.2
# 0.29.1
## What's Changed
### Sorting of usings with underscore differs from Visual Studio [#1327](https://github.com/belav/csharpier/issues/1327)
CSharpier now sorts `_` to the bottom of usings.
```c#
using SomeCompany.MWord;
using SomeCompany.ZWord;
using SomeCompany._Word;
```
### Process cannot access the file "....net8.0\any\server.log" while running multiple extensions. [#1324](https://github.com/belav/csharpier/issues/1324)
CSharpier Server now uses a log file name based on the port that it is starting on to avoid concurrency issues trying to access the same log file

**Full Changelog**: https://github.com/belav/csharpier/compare/0.29.0...0.29.1
# 0.29.0
## Breaking Changes
### The formatting command will now exit with an error code of 1 if one of the target files cannot be compiled [#1131](https://github.com/belav/csharpier/issues/1131)
Prior to 0.29.0 if csharpier encountered a file that could not be compiled it would treat it as a warning and exit with a code of 0.  
As of 0.29.0 a file that cannot be compiled is now treated as an error and csharpier will exit with code 1

## What's Changed
### Enforce trailing commas in object and collection initializer [#668](https://github.com/belav/csharpier/issues/668)
CSharpier will now add trailing commas automatically where appropriate. It will collapse to a single line and remove the trailing comma in cases where everything fits on one line.
```c#
// input
public enum SomeEnum
{
    Value1,
    Value2
}

string[] someArray = new string[]
{
    someLongValue_____________________________________________,
    someLongValue_____________________________________________
};

string[] someArray = new string[]
{
    someValue,
    someValue,
};

// 0.29.0
public enum SomeEnum
{
    Value1,
    Value2,
}

string[] someArray = new string[]
{
    someLongValue_____________________________________________,
    someLongValue_____________________________________________,
}

string[] someArray = new string[] { someValue, someValue };
```
Many thanks go to @dawust for the contribution.

### Support for formatting custom file extensions [#1220](https://github.com/belav/csharpier/issues/1220)
Prior to 0.29.0 csharpier would only format files with an extension of .cs or .csx. It is now possible to configure csharpier to format other files extensions, and to specify configuration options per file extension.
See https://csharpier.com/docs/Configuration#configuration-overrides for more details.

### Invalid blank line being added with lambda returning collection expression [#1306](https://github.com/belav/csharpier/issues/1306)
```c#
// input & expected output
CallMethod(_ =>
    [
        LongValue________________________________________________,
        LongValue________________________________________________,
    ]
);

// 0.28.2
CallMethod(_ =>

    [
        LongValue________________________________________________,
        LongValue________________________________________________,
    ]
);

```
### Switch expressions do not break consistently with other lambdas [#1282](https://github.com/belav/csharpier/issues/1282)
Prior to 0.29.0 csharpier would break before the `=>` in switch expression arms. It now breaks after them to be consistent with other lambda expressions.
```c#
// 0.28.2
return someEnum switch
{
    Value1 => someOtherValue,
    Value2
    or Value3
        => someValue________________________________________________________________________,
    Value4
        => someValue_____________________________________________________________________________,
};

// 0.29.0
return someEnum switch
{
    Value1 => someOtherValue,
    Value2 or Value3 =>
        someValue________________________________________________________________________,
    Value4 =>
        someValue_____________________________________________________________________________,
};

```
### Formatting of empty collection initializer for huge type [#1268](https://github.com/belav/csharpier/issues/1268)
Empty collection expression initializers formatting was including a break plus indentation resulting in poor formatting.
```c#
// 0.28.2
var someObject = new List<(
    int Field1__________________________________,
    int Field2__________________________________
)>
{
    };

// 0.29.0
var someObject = new List<(
    int Field1__________________________________,
    int Field2__________________________________
)>
{ };

```

Thanks go to @Rudomitori for the contribution

### Switch expression single line broken when preceded by comment [#1262](https://github.com/belav/csharpier/issues/1262)
Improved formatting for short expression arms that have a leading comment.
```c#
// 0.28.2
return someValue switch
{
    // comment
    Some.One
        => 1,
    Some.Two => 2,
};

return someValue switch
{
    Some.One => 1,
    // comment
    Some.Two
        => 2,
};

// 0.29.0
return someValue switch
{
    // comment
    Some.One => 1,
    Some.Two => 2,
};

return someValue switch
{
    Some.One => 1,
    // comment
    Some.Two => 2,
};

```
### Incorrect formatting of ternary expression with a comment after an interpolated string [#1258](https://github.com/belav/csharpier/issues/1258)
Fixed bug with comments on a ternary expression that resulted in invalid code.
```c#
// input & expected output
public string TrailingComment = someCondition
    ? $"empty" // trailing comment
    : someString;

// 0.28.2
public string TrailingComment = someCondition ? $"empty" // trailing comment : someString;

```
### Formatting for indexer parameters should mostly be the same as for method parameters. [#1255](https://github.com/belav/csharpier/issues/1255)
Improved formatting of indexed properties that contained attributes.
```c#
// input & expected output
public class ClassName
{
    public string this[
        [SomeAttribute] int a________________________________,
        [SomeAttribute] int b________________________________
    ] => someValue;
}

// 0.28.2
public class ClassName
{
    public string this[[SomeAttribute] int a________________________________, [SomeAttribute]
        int b________________________________] => someValue;
}

```

### Do not overwrite `CSharpier_Check` when already set. [#1314](https://github.com/belav/csharpier/pull/1314)
Fixed a bug with csharpier.msbuild where it would overwrite the `CSharpier_Check` value in some cases.

Thanks go to @PetSerAl for the contribution

### The CLI has contradictory message about directoryOrFile being required [#1296](https://github.com/belav/csharpier/issues/1296)
The help text for the cli has been improved to better indicate when `directoryOrFile` is required.

Thanks go to @marcinjahn for the contribution

### Fullwidth unicode characters should be accounted for in print width [#260](https://github.com/belav/csharpier/issues/260)
CSharpier now considers full width unicode characters such as `가` to be 2 spaces wide when determining how to format code.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.28.2...0.29.0
# 0.28.2
## What's Changed
### Pipe to `dotnet csharpier` fails when subdirectory is inaccessible [#1240](https://github.com/belav/csharpier/pull/1240)
When running the following CSharpier would look for config files in subdirectories of the `pwd`. This could lead to exceptions if some of those directories were inaccessible.
```
echo "namespace Foo { public class Bar { public string Baz {get;set;}}}" | dotnet csharpier
```

Thanks go to @jamesfoster for reporting the issue.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.28.1...0.28.2
# 0.28.1
## What's Changed
### Third party .editorconfig leading to: Error Failure parsing editorconfig files [#1227](https://github.com/belav/csharpier/issues/1227)
When CSharpier encountered an invalid `.editorconfig` file, it would throw an exception and not format files. These files could appear in 3rd party code (for example within node_modules). CSharpier now ignores invalid lines in `.editorconfigs`


Thanks go to @K0Te for reporting the issue

**Full Changelog**: https://github.com/belav/csharpier/compare/0.28.0...0.28.1
# 0.28.0
## What's Changed
### Fix dedented method call if there is a long chain [#1154](https://github.com/belav/csharpier/issues/1154)
In some cases of method chains, the first invocation would end up dedented.

```c#
// 0.27.3
o.Property.CallMethod(
    someParameter_____________________________,
    someParameter_____________________________
)
    .CallMethod()
    .CallMethod();

// 0.28.0
o.Property.CallMethod(
        someParameter_____________________________,
        someParameter_____________________________
    )
    .CallMethod()
    .CallMethod();
```
### Extra newline in switch case statement with curly braces [#1192](https://github.com/belav/csharpier/issues/1192
If a case statement started with a block it would get an extra new line
```c#
// 0.27.3
switch (someValue)
{
    case 0:
    {
        // dedented because the only statement is a block
        break;
    }

    case 1:

        {
            // indented because there are two statements, a block then a break
        }
        break;
}

// 0.28.0
// 0.27.3
switch (someValue)
{
    case 0:
    {
        // dedented because the only statement is a block
        break;
    }

    case 1:
        {
            // indented because there are two statements, a block then a break
        }
        break;
}
```

Thanks go to @emberTrev for reporting the bug.

### Handle more editorconfig glob patterns. [#1214](https://github.com/belav/csharpier/issues/1214)
The editorconfig parsing was not handling glob patterns that contained braces.
```editorconfig
# worked in 0.27.3
[*.cs]
indent_size = 4
tab_width = 4

# did not work in 0.27.3
[*.{cs,csx}]
indent_size = 4
tab_width = 4

# did not work in 0.27.3
[*.{cs}]
indent_size = 4
tab_width = 4
```

Thanks go to @kada-v for reporting the bug 

### Ignore-start combined with regions throws exception [#1197](https://github.com/belav/csharpier/issues/1197)
The following code would throw an exception, it is now working as expected.
```c#
class ClassName
{
    #region Region
    // csharpier-ignore-start
    public string   Field;
    // csharpier-ignore-end
    #endregion
}
```
Thanks go to @davidescapolan01 for reporting the bug

### Cannot format project containing editorconfig [#1194](https://github.com/belav/csharpier/issues/1194)
On some OSs the following would cause an exception.
```bash
dotnet new console -n foo
cd foo
dotnet new editorconfig
dotnet csharpier ./
```

Thanks go to @hashitaku for contributing the fix.

### Expose IncludeGenerated in CodeFormatterOptions [#1215](https://github.com/belav/csharpier/issues/1215)
`CodeFormatterOptions.IncludeGenerated` is now available for the SDK.

### Returning errors + status from csharpier http server [#1191](https://github.com/belav/csharpier/pull/1191)
Improved the http server that CSharpier will soon use to facilitate formatting by plugins. The formatting request now returns errors and a status for each file formatted.
This allows the plugin to provide more information to the user when they attempt to format a file. The plugins will be updated to use the http server option for CSharpier 0.28.0+


**Full Changelog**: https://github.com/belav/csharpier/compare/0.27.3...0.28.0
# 0.27.3
## What's Changed
### Add more options to CodeFormatterOptions [#1172](https://github.com/belav/csharpier/issues/1172)
The API for CSharpier was only exposing `CodeFormatterOptions.PrintWidth`. It is now in sync with the CLI and exposes all of the available options
```c#
public class CodeFormatterOptions
{
    public int Width { get; init; } = 100;
    public IndentStyle IndentStyle { get; init; } = IndentStyle.Spaces;
    public int IndentSize { get; init; } = 4;
    public EndOfLine EndOfLine { get; init; } = EndOfLine.Auto;
}
```

Thanks go to @Phault for the contribution
### Extra indent when call method on RawStringLiteral [#1169](https://github.com/belav/csharpier/issues/1169)
When a raw string literal was the first argument to a method call, it was getting an extra indent.

```c#
// input & expected output
CallMethod(
    """
    SomeRawString
    """.CallMethod()
);

// 0.27.2
CallMethod(
    """
        SomeRawString
        """.CallMethod()
);

```

Thanks go to @Rudomitori for reporting the bug.
### Using aliases sorting is not always the same depending on the input order [#1168](https://github.com/belav/csharpier/issues/1168)
Using aliases were not sorting properly, resulting differing outputs and unstable formatting.

Inputs of

```c#
using A = string;
using B = string;
using C = string;
using D = string;
```
And
```c#
using D = string;
using C = string;
using B = string;
using A = string;
```
Now always result in properly sorted output of
```c#
using A = string;
using B = string;
using C = string;
using D = string;
```

Thanks go to @Araxor for reporting the bug.
### Spread (in collection expression) are not formatted [#1167](https://github.com/belav/csharpier/issues/1167)
The spread element was unformatted, and left as is. It is now formatted as follows.
```c#
int[] someArray = [.. someOtherArray];
int[] someOtherArray = [.. value1, .. value2, .. value3];

int[] someOtherArray =
[
    .. value1________________________________,
    .. value2________________________________,
    .. value3________________________________
];
```

Thanks go to @jods4 for reporting the bug.
### Fix empty line before collection expression in attribute [#1164](https://github.com/belav/csharpier/pull/1160)
A collection expression in an attribute resulted in an extra line before the collection expression.
```c#
// input & expected output
[SomeAttribute(
    [
        someValue_______________________________________________,
        someValue_______________________________________________,

    ]
)]
class ClassName { }

// 0.27.2
[SomeAttribute(

    [
        someValue_______________________________________________,
        someValue_______________________________________________,
    ]
)]
class ClassName { }

```

Thanks go to @Rudomitori for reporting the bug.
### using static System.* usings not ordered before other static usings like using System.* ones [#1162](https://github.com/belav/csharpier/issues/1162)
Static usings were not following the rule that `System.*` should be sorted to the top.
```c#
// input & expected output
using static System;
using static System.Web;
using static AWord;
using static ZWord;

// 0.27.2
using static AWord;
using static System;
using static System.Web;
using static ZWord;
```

### Remove hash from version [#1144](https://github.com/belav/csharpier/issues/1144)
When `.net8` support was added, CSharpier started including a commit hash in the version number output. This was due to a [breaking change](https://github.com/dotnet/sdk/issues/34568) in the sdk.
```bash
> dotnet csharpier --version
0.27.2+b456544aad8957d0e2026afe1a37544bb74552ba
```

CSharpier no longer includes the commit hash
```bash
> dotnet csharpier --version
0.27.3
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.27.2...0.27.3
# 0.27.2
## What's Changed
### Orphan variable since 0.27.1 [#1153](https://github.com/belav/csharpier/issues/1153)
0.27.1 introduced the following formatting regression, resulting in short variables being orphaned on a line
```c#
// 0.27.1
o
    .Property.CallMethod(
        someParameter_____________________________,
        someParameter_____________________________
    )
    .CallMethod()
    .CallMethod();

// 0.27.2
o.Property.CallMethod(
    someParameter_____________________________,
    someParameter_____________________________
)
    .CallMethod()
    .CallMethod();
```

Thanks go to @aurnoi1 for reporting the bug

### Better support for CSharp Script [#1141](https://github.com/belav/csharpier/issues/1141)
Version 0.27.1 parsed `.csx` files as if they were C#, so it could only format simple ones. It now parses them as CSharpScript files so it can format them properly.

Thanks go to @Eptagone for reporting the bug.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.27.1...0.27.2
# 0.27.1
## What's Changed
### Support for CSharp Script [#1141](https://github.com/belav/csharpier/issues/1141)
Previously CSharpier would only format files matching `*.cs` which prevented it from formatting C# script files. It now formats `*.{cs,csx}`

Thanks go to @Eptagone for the suggestion
### Weird formatting of invocation chain [#1130](https://github.com/belav/csharpier/issues/1130)
Invocation chains that started with an identifier <= 4 characters were causing a strange break in the first method call. There were other edge cases cleaned up while working on the fix.

```c#
// 0.27.0
var something________________________________________ = x.SomeProperty.CallMethod(
    longParameter_____________,
    longParameter_____________
)
    .CallMethod();

// 0.27.1
var something________________________________________ = x
    .SomeProperty.CallMethod(longParameter_____________, longParameter_____________)
    .CallMethod();
```

```c#
// 0.27.0
var someLongValue_________________ = memberAccessExpression[
    elementAccessExpression
].theMember______________________________();

// 0.27.1
var someLongValue_________________ = memberAccessExpression[elementAccessExpression]
    .theMember______________________________();
```

```c#
// 0.27.0
someThing_______________________
    ?.Property
    .CallMethod__________________()
    .CallMethod__________________();

// 0.27.1
someThing_______________________
    ?.Property.CallMethod__________________()
    .CallMethod__________________();
```

Thanks go to @Rudomitori for reporting the issue
### "Failed syntax tree validation" for raw string literals [#1129](https://github.com/belav/csharpier/issues/1129)
When an interpolated raw string changed indentation due to CSharpier formatting, CSharpier was incorrectly reporting it as failing syntax tree validation.
```c#
// input
CallMethod(CallMethod(
   $$"""
   SomeString
   """, someValue));

// output
CallMethod(
    CallMethod(
        $$"""
        SomeString
        """,
        someValue
    )
);
```
Thanks go to @Rudomitori for reporting the issue

### Adding experimental support using HTTP for the extensions to communicate with CSharpier [#1137](https://github.com/belav/csharpier/pull/1137)
The GRPC support added in 0.27.0 increased the size of the nuget package significantly and has been removed.

CSharpier can now start a kestrel web server to support communication with the extensions once they are all updated.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.27.0...0.27.1
# 0.27.0
## What's Changed
### Improve formatting of lambda expressions [#1066](https://github.com/belav/csharpier/pull/1066)
Many thanks go to @Rudomitori for contributing a number of improvements to the formatting of lambda expressions.

Some examples of the improvements.
```c#
// input
var affectedRows = await _dbContext.SomeEntities
    .ExecuteUpdateAsync(
        x => 
            x.SetProperty(x => x.Name, x => command.NewName)
                .SetProperty(x => x.Title, x => command.NewTItle)
                .SetProperty(x => x.Count, x => x.Command.NewCount)
    );

// 0.27.0
var affectedRows = await _dbContext.SomeEntities
    .ExecuteUpdateAsync(x =>
        x.SetProperty(x => x.Name, x => command.NewName)
            .SetProperty(x => x.Title, x => command.NewTItle)
            .SetProperty(x => x.Count, x => x.Command.NewCount)
    );
```

```c#
// input
builder.Entity<IdentityUserToken<string>>(b =>
{
    b.HasKey(
        l =>
            new
            {
                l.UserId,
                l.LoginProvider,
                l.Name
            }
    );
    b.ToTable("AspNetUserTokens");
});

// 0.27.0
builder.Entity<IdentityUserToken<string>>(b =>
{
    b.HasKey(l => new
    {
        l.UserId,
        l.LoginProvider,
        l.Name
    });
    b.ToTable("AspNetUserTokens");
});
```

```c#
// input
table.PrimaryKey(
    "PK_AspNetUserTokens",
    x =>
        new
        {
            x.UserId,
            x.LoginProvider,
            x.Name
        }
);

// 0.27.0
table.PrimaryKey(
    "PK_AspNetUserTokens",
    x => new
    {
        x.UserId,
        x.LoginProvider,
        x.Name
    }
);
```

### `readonly ref` is changed to `ref readonly` causing error CS9190 [#1123](https://github.com/belav/csharpier/issues/1123)
CSharpier was sorting modifiers in all places they occurred. Resulting the following change that led to code that would not compile.
```c#
// input
void Method(ref readonly int someParameter) { }

// 0.26.7
void Method(readonly ref int someParameter) { }

// 0.27.0
void Method(ref readonly int someParameter) { }
```
Thanks go to @aurnoi1 for reporting the bug
### #if at the end of collection expression gets eaten [#1119](https://github.com/belav/csharpier/issues/1119)
When a collection expression contained a directive immediately before the closing bracket, that directive was not included in the output.

```c#
// input
int[] someArray =
[
    1
#if DEBUG
    ,
    2
#endif
];

// 0.26.7
int[] someArray = [1];

// 0.27.0
int[] someArray =
[
    1
#if DEBUG
    ,
    2
#endif
];
```

Thanks go to @Meowtimer for reporting the bug
### CSharpier.MsBuild - Set Fallback for dotnetcore3.1 or net5.0 applications [#1111](https://github.com/belav/csharpier/pull/1111)
CSharpier.MsBuild made an assumption that the project being built would be built using net6-net8 and failed when the project was built with earlier versions of dotnet.

It now falls back to trying to use `net8`

Thanks go to @samtrion for the contribution
### Allow empty/blank lines in object initializers [#1110](https://github.com/belav/csharpier/issues/1110)
Large object initializers now retain single empty lines between initializers.

```c#
vvar someObject = new SomeObject
{
    NoLineAllowedAboveHere = 1,

    ThisLineIsOkay = 2,

    // comment
    AndThisLine = 3,
    DontAddLines = 4,
};
```

Thanks go to @Qtax for the suggestion
### Add option to allow formatting auto generated files. [#1055](https://github.com/belav/csharpier/issues/1055
By default CSharpier will not format files that were generated by the SDK, or files that begin with `<autogenerated />` comments.

Passing the option `--include-generated` to the CLI will cause those files to be formatted.

### Format raw string literals indentation [#975](https://github.com/belav/csharpier/issues/975)
CSharpier now adjusts the indentation of raw string literals if the end delimiter is indented.

```c#
// input
var someString = """
            Indent based on previous line
            """;

var doNotIndentIfEndDelimiterIsAtZero = """
Keep This
    Where It
Is
""";

// 0.26.7
var someString = """
            Indent based on previous line
            """;

var doNotIndentIfEndDelimiterIsAtZero = """
Keep This
    Where It
Is
""";

// 0.27.0
var someString = """
    Indent based on previous line
    """;

var doNotIndentIfEndDelimiterIsAtZero = """
Keep This
    Where It
Is
""";
```

Thanks go to @jods4 for reporting the issue
### Incorrect indentation on a multi-line statement split by comments [#968](https://github.com/belav/csharpier/issues/968
CSharpier was not properly indenting an invocation chain when it was being split by comments.
```c#
// input
var someValue =
    // Some Comment
    CallSomeMethod()
        // Another Comment
        .CallSomeMethod();

// 0.26.7
var someValue =
// Some Comment
CallSomeMethod()
    // Another Comment
    .CallSomeMethod();

// 0.27.0
var someValue =
    // Some Comment
    CallSomeMethod()
        // Another Comment
        .CallSomeMethod();
```

Thanks go to @tyrrrz for reporting the issue
### Adding experimental support for GRPC for the extensions to communicate with CSharpier [#944](https://github.com/belav/csharpier/pull/944)
Currently the extensions for CSharpier send data to a running instance of CSharpier by piping stdin/stdout back and forth. This approach has proved problematic and hard to extend.

As of 0.27.0, CSharpier can run a GRPC server to allow communication with the extensions once they are all updated.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.26.7...0.27.0
# 0.26.7
## What's Changed
### Keep Field.Method() on the same line when breaking long method chain [#1010](https://github.com/belav/csharpier/issues/1010)
0.26.0 introduced changes that broke long invocation chains on fields/properties as well as methods. That change has been reverted after community feedback.

```c#
// 0.26.0
var loggerConfiguration = new LoggerConfiguration()
    .Enrich
    .FromLogContext()
    .Enrich
    .WithProperty("key", "value")
    .Enrich
    .WithProperty("key", "value")
    .Enrich
    .WithProperty("key", "value")
    .Enrich
    .WithProperty("key", "value")
    .WriteTo
    .Console(outputTemplate: "template");

// 0.26.7
var loggerConfiguration = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .Enrich.WithProperty("key", "value")
    .Enrich.WithProperty("key", "value")
    .Enrich.WithProperty("key", "value")
    .Enrich.WithProperty("key", "value")
    .WriteTo.Console(outputTemplate: "template");
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.26.6...0.26.7
# 0.26.6
## What's Changed
### CSharpier incorrectly reports problems with differing line endings as "The file did not end with a single newline"[#1067](https://github.com/belav/csharpier/issues/1067)
If CSharpier was validating that a file was formatted, and that file contained only `\n` but CSharpier was configured to use `\r\n`, then it would report the problem as `The file did not end with a single newline`

CSharpier added support for reading line ending configuration from an `.editorconfig` which could contain `end_of_line = crlf` so some users were unknowingly configuring CSharpier to use `\r\n`

CSharpier now correctly reports the problem as `The file contained different line endings than formatting it would result in.`

**Full Changelog**: https://github.com/belav/csharpier/compare/0.26.5...0.26.6
# 0.26.5
## What's Changed
### 0.26.4 sorts `NSubstitute` before `Newtonsoft.Json` [#1061](https://github.com/belav/csharpier/issues/1061)
The using sorting in `0.26.4` was taking into account case.

```c#
// 0.26.4
using System;
using NSubstitute;
using Newtonsoft.Json;

// 0.26.5
using System;
using Newtonsoft.Json;
using NSubstitute;
```

Thanks go to @loraderon for contributing the fix.

### Extra newline added when using a collection expression with { get; } [#1063](https://github.com/belav/csharpier/issues/1063)
A collection expression in a property initializer was including an extra new line.
```c#
// 0.26.4
public class ClassName
{
    public List<DayOfWeek> DaysOfWeek { get; } =

        [
            DayOfWeek.Sunday,
            // snip
            DayOfWeek.Saturday
        ];    
}

// 0.26.5
public class ClassName
{
    public List<DayOfWeek> DaysOfWeek { get; } =
        [
            DayOfWeek.Sunday,
            // snip
            DayOfWeek.Saturday
        ];    
}
```
Thanks go to @SapiensAnatis for contributing the fix.

### Comments at the end of a collection expression should be indented [#1059](https://github.com/belav/csharpier/issues/1059)
When the close bracket on a collection expression had a leading comment, it had the same indentation as the bracket.
```c#
// 0.26.4
host.AddSection(
    name: "Kontakt Libraries (Third Party)",
    tags: Tags.SamplesUsed,
    tasks:
    [
    // TODO: Add any used third party instruments below as you discover them.
    ]
);

// 0.26.5
host.AddSection(
    name: "Kontakt Libraries (Third Party)",
    tags: Tags.SamplesUsed,
    tasks:
    [
        // TODO: Add any used third party instruments below as you discover them.
    ]
);
```

Thanks go to @fgimian for reporting the problem

**Full Changelog**: https://github.com/belav/csharpier/compare/0.26.4...0.26.5
# 0.26.4
## What's Changed
### Spacing bugs related to C#12 collection expressions [#1049](https://github.com/belav/csharpier/issues/1049) [#1047](https://github.com/belav/csharpier/issues/1047)
There were a number of cases where CSharpier was including extra blank lines, an extra space, or not formatting contents of collection expressions.
```c#
// 0.26.3
var a = new A { B =  [1, 2, 3] };

List<string> items = [// My item
    "Hello",];

items.AddRange(

    [
        LongValue________________________________________________,
        LongValue________________________________________________
    ]
);

items =  [];
items ??=  [];

class SomeClass
{
    public SomeValue SomeProperty =>

        [
            LongValue________________________________________________,
            LongValue________________________________________________
        ];

    public SomeValue Method() =>

        [
            LongValue________________________________________________,
            LongValue________________________________________________
        ];
}

// 0.26.4
var a = new A { B = [1, 2, 3] };

List<string> items =
[
    // My item
    "Hello",
];

items.AddRange(
    [
        LongValue________________________________________________,
        LongValue________________________________________________
    ]
);

items = [];
items ??= [];

class SomeClass
{
    public SomeValue SomeProperty =>
        [
            LongValue________________________________________________,
            LongValue________________________________________________
        ];

    public SomeValue Method() =>
        [
            LongValue________________________________________________,
            LongValue________________________________________________
        ];
}


```


Thanks go to @fgimian and @JoshWoodArup for reporting the issues
### Usings sorting differs based on system culture [#1051](https://github.com/belav/csharpier/issues/1051)
The sorting of Usings was done in a culture specific manner, resulting in unexpected behavior.\
In Czech (cs-CZ) the `ch` is a "single letter" which is placed between `h` and `i`, which resulted in the following sorting behavior.
```c#
// 0.26.3
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.ApplicationInsights.Channel;

// 0.26.4
using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
```

Thanks go to @davidkudera for the contribution

**Full Changelog**: https://github.com/belav/csharpier/compare/0.26.3...0.26.4
# 0.26.3
## What's Changed
### C#12 Collection expressions are prefixed with two spaces [#1009](https://github.com/belav/csharpier/issues/1009)
```c#
// 0.26.0
List<int> ids =  [];

// 0.26.3
List<int> ids = [];
```

Thanks go to @Jackenmen for reporting the problem.
### CSharpier inserts extra spaces around the contents of collection expressions [#1002](https://github.com/belav/csharpier/issues/1002)
```c#
// 0.26.0
List<int> ids = [ ];
List<int> ids = [ 1, 2, 3 ];

// 0.26.3
List<int> ids = [];
List<int> ids = [1, 2, 3];
```

Thanks go to @golavr for reporting the problem.
### Configuration files not respected for stdin [#1028](https://github.com/belav/csharpier/issues/1028)
When piping a file to csharpier via stdin, CSharpier uses the working directory to locate any configuration files. This was broken with `0.26.0`.

Thanks go to @kikniknik for reporting the problem.

### Modify CSharpier.MSBuild to use NETCoreSdkVersion to detect which sdk to use for running CSharpier [#1022](https://github.com/belav/csharpier/issues/1022) [#1027](https://github.com/belav/csharpier/issues/1027)
Previously CSharpier.MSBuild was using `targetFramework` to determine which version of CSharpier to run. This was problematic when there were multiple target frameworks, or the project was targeting a superset such as `net8.0-windows`

It now makes use of `NETCoreSdkVersion` to determine which version of CSharpier to run.

Thanks go to @Tyrrrz for the suggestion and to @Cjewett for the contribution to make it work
### CSharpierIgnore not respected when recursively finding .editorconfig
When looking for `.editorconfig` files, CSharpier looks for them recursively in the current directory. This logic was not taking into account any files or directories ignored by a `.csharpierignore`.

Thanks go to @sebastieng84 for the contribution.
### Optimize editorconfig lookups when piping files [#1039](https://github.com/belav/csharpier/pull/1039)
CSharpier now only looks for an `.editorconfig` for the file being piped to CSharpier. Under normal usage it recursively looks for all possible `.editorconfig` files for the given directory. 

**Full Changelog**: https://github.com/belav/csharpier/compare/0.26.2...0.26.3
# 0.26.2
## What's Changed
### CSharpier.MsBuild does not support DotNet 8 [#1012](https://github.com/belav/csharpier/issues/1012)
When using CSharpier.MsBuild in a setting where the project targeted net8.0 and only the net8 sdk was installed, CSharpier.MsBuild would attempt to run the net7.0 version of csharpier which failed.

Thanks go to @aditnryn for the fix
### Global System using directives should be sorted first [#1003](https://github.com/belav/csharpier/issues/1003)
Global using were not sorting `System` to the top, which was inconsistent with regular using.

```c#
// 0.26.1
global using ZWord;
global using AWord;
global using System.Web;
global using System;

// 0.26.2
global using System;
global using System.Web;
global using AWord;
global using ZWord;
```

Thanks go to @vipentti for the fix

**Full Changelog**: https://github.com/belav/csharpier/compare/0.26.1...0.26.2
# 0.26.1
## What's Changed
### Editorconfig with duplicated sections was freezing IDE's [#989](https://github.com/belav/csharpier/issues/989)
CSharpier was unable to parse an `.editorconfig` file that contained duplicate sections and would crash. This would result in a hung IDE.
```
[*]
insert_final_newline = true

[*]
spelling_languages = en-us
```

Thanks go to @echoix for helping track this down.

### A .csharpierrc file anywhere above a file now takes priority over any .editorconfig [#987](https://github.com/belav/csharpier/issues/987)
Given the following setup
```
/src/.editorconfig
/src/ProjectName/.editorconfig
/src/.csharpierrc
```

Originally with 0.26.0, the `/src/ProjectName/.editorconfig` file would be used for determining the configuration options for a file within `src/ProjectName`. This resulted in the existing options within `.csharpierrc` being ignored.

With 0.26.1, if a `.csharpierrc` exists anywhere above a given file, it will be used to determine the configuration options.

Thanks go to @parched for reporting the issue.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.26.0...0.26.1
# 0.26.0
## What's Changed
### EditorConfig Support
CSharpier will now read configuration options from an `.editorconfig`. See https://csharpier.com/docs/Configuration for more details.

### Net8 Support
CSharpier now supports the .net8 sdk. It still supports net6 and net7.

### Sorting of using directives [#661](https://github.com/belav/csharpier/issues/661)
CSharpier now sorts using statements. It follows the following rules
```c#
global using System.Linq; // sort global first
using System; // sort anything in System
using NonSystem; // sort anything non-system
using static Static; // sort static
using Alias = Z; // sort alias
using SomeAlias = A;
#if DEBUG // finally any usings in #if's
using Z; // contents are not sorted as of now
using A;
#endif
```
### Remove line before the content of a bracketless if/else statement [#979](https://github.com/belav/csharpier/issues/979)
```c#
// input
if (true)

    CallMethod();
else if (false)

    CallMethod();
else

    CallMethod();

for (; ; )

    CallMethod();

while (true)

    CallMethod();

// 0.26.0
if (true)
    CallMethod();
else if (false)
    CallMethod();
else
    CallMethod();

for (; ; )
    CallMethod();

while (true)
    CallMethod();
```

Thanks go to @Infinite-3D for reporting
### Support C# 12 primary constructors on structs [#969](https://github.com/belav/csharpier/issues/969)
CSharpier now supports primary constructors on structs
```c#
public struct NamedItem2(
    string name1,
    string name2
)
{
    public string Name1 => name1;
    public string Name2 => name1;
}
```
### Support C# 12 collection expressions [#964](https://github.com/belav/csharpier/issues/964
CSharpier now supports collection expressions
```c#
int[] a =  [ 1, 2, 3, 4, 5, 6, 7, 8 ];

Span<int> b =  [ 'a', 'b', 'c', 'd', 'e', 'f', 'h', 'i' ];

string[] c =
[
    "________________________",
    "________________________",
    "________________________",
    "________________________"
];

int[][] d =
[
    [1, 2, 3],
    [4, 5, 6],
    [7, 8, 9]
];
```

Thanks go to @meenzen for reporting
### MSBuild - when a file fails to compile csharpier interferes with getting you clickable links to the compilation errors. [#957](https://github.com/belav/csharpier/issues/957)
Build errors will now display properly when using CSharpier.MSBuild
### Format element access properly in long invocation chains [#956](https://github.com/belav/csharpier/issues/956)
```c#
// 0.25.0
var x = someLongNameField.CallMethod____________________________________().AccessArray[
    1
].Property_______________;

// 0.26.0
var x = someLongNameField
    .CallMethod____________________________________()
    .AccessArray[1]
    .Property_______________;
```
### Improvements to visible whitespace in console output. [#953](https://github.com/belav/csharpier/issues/953)
When using `cshapier --check` whitespace is now only visible in the following situations

When an otherwise empty line contains whitespace
```
----------------------------- Expected: Around Line 4 -----------------------------
    private string field1;

    private string field2;
----------------------------- Actual: Around Line 4 -----------------------------
    private string field1;
····
    private string field2;
```

When a line has extra trailing whitespace
```
----------------------------- Expected: Around Line 3 -----------------------------
{
    private string field1;
}
----------------------------- Actual: Around Line 3 -----------------------------
{
    private string field1;····
}
```
### MSBuild is not encoding using UTF8 [#947](https://github.com/belav/csharpier/issues/947)
When CSharpier.MSBuild ran into a failed csharpier check, it was not encoding the std-error output with UTF8. This resulted in messages such as
```
----------------------------- Expected: Around Line 3 -----------------------------
{
┬╖┬╖┬╖┬╖private┬╖string┬╖field1;
}
----------------------------- Actual: Around Line 3 -----------------------------
{
┬╖┬╖┬╖┬╖private┬╖string┬╖field1;┬╖┬╖┬╖┬╖
}
```
Thanks go to @Tyrrrz for reporting
### Comment inside raw string literal is lost when file is formatted. [#937](https://github.com/belav/csharpier/issues/937)
```c#
// input
var rawLiteralWithExpressionThatWeDontFormat = new StringContent(
    // this comment shouldn't go away
    $$"""
      {
          "params": "{{searchFilter switch
{
    SearchFilter.Video => "EgIQAQ%3D%3D",
    _ => null
}}}"
      }
      """
);

// 0.25.0
var rawLiteralWithExpressionThatWeDontFormat = new StringContent(
    $$"""
      {
          "params": "{{searchFilter switch
{
    SearchFilter.Video => "EgIQAQ%3D%3D",
    _ => null
}}}"
      }
      """
);
```

Thanks go to @Tyrrrz for reporting
### Allow line endings to be configurable [#935](https://github.com/belav/csharpier/issues/935)
CSharpier now supports the following options for line endings. The default is `auto`
- "auto" - Maintain existing line endings (mixed values within one file are normalised by looking at what's used after the first line)
- "lf" – Line Feed only (\n), common on Linux and macOS as well as inside git repos
- "crlf" - Carriage Return + Line Feed characters (\r\n), common on Windows

Thanks go to @phuhl for the feature request
### Avoid breaking only around binary expression but not binary expression itself [#924](https://github.com/belav/csharpier/issues/924)
```c#
// 0.25.0
if (
    someLongStatement == true || someOtherStatement________________________________ == false
)

// 0.26.0
if (someLongStatement == true || someOtherStatement________________________________ == false)
```

Thanks go to @Nixxen for reporting
### Nested loops without brackets should not be indented [#867](https://github.com/belav/csharpier/issues/867)
```c#
// 0.25.0
foreach (var subsequence in sequence)
    foreach (var item in subsequence)
        item.DoSomething();

// 0.26.0
foreach (var subsequence in sequence)
foreach (var item in subsequence)
    item.DoSomething();
```
Thanks go to @Rudomitori for the contribution
**Full Changelog**: https://github.com/belav/csharpier/compare/0.25.0...0.26.0
# 0.25.0
## Breaking Changes
### Improve if directive formatting [#404](https://github.com/belav/csharpier/issues/404)
The `preprocessorSymbolSets` configuration option is no longer supported. 
CSharpier can now parse and format the full range of `#if` preprocessor statements so it is no longer required.
```
// 0.24.2 - supported some basic versions of #if
#if DEBUG
// some code 
#endif

// 0.25.0 - supports the full range of #if including nested statements
// would require the use of the preprocessorSymbolSets configuration option previously 
#if (DEBUG && !NET48) || MONO
// some code
#if NET6_0
// some other code
#endif 
#endif
```

## What's Changed
### Sort Modifiers [#725](https://github.com/belav/csharpier/issues/725)
CSharpier will now sort modifiers according to the defaults for [IDE0036](https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/style-rules/ide0036#csharp_preferred_modifier_order)
```c#
// input
public override async Task Method1() { } 
async public override Task Method2() { }

// output
public override async Task Method1() { } 
public override async Task Method2() { }
```

Thanks go to @glmnet for the contribution

### Support c# 12 features [#883](https://github.com/belav/csharpier/issues/883)
CSharpier now supports formatting 
[Primary Constructors](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-12#primary-constructors),
[Alias any typ](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-12#alias-any-type), and
[Default lambda parameters](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new/csharp-12#default-lambda-parameters)

### Support for log levels [#875](https://github.com/belav/csharpier/issues/875)
CSharpier now supports `--loglevel` with the CLI and `CSharpier_LogLevel` for MSBuild. This changes the level of logging output. Valid options are:
- None
- Error
- Warning
- Information (default)
- Debug

Thanks go to @samtrion for the suggestion

### CSharpier removes blank line before unsafe block [#917](https://github.com/belav/csharpier/issues/917)
CSharpier was not honoring lines that appeared before `unsafe`
```c#
// input
var x = 1;

unsafe
{
    // should retain empty line
}

// 0.24.2
var x = 1;
unsafe
{
    // should retain empty line
}

// 0.25.0
var x = 1;

unsafe
{
    // should retain empty line
}
```

Thanks go to @fgimian for reporting the bug

### Adding ability to bypass CSharpier when using CSharpier.MsBuild [#914](https://github.com/belav/csharpier/issues/914)
In some instances it is desirable to completely bypass CSharpier.MsBuild, this can now be done with the `CSharpier_Bypass` property.
```bash
dotnet publish -c release -o /app --no-restore /p:CSharpier_Bypass=true
```

Thanks go to @OneCyrus for the suggestion

### Strong Name Sign Assemblies [#911](https://github.com/belav/csharpier/issues/911)
CSharpier is now strong name signed so that it can be used in packages that are strong name signed.

Thanks go to @TwentyFourMinutes for the suggestions and to @goelhardik for strong name signing [Ignore](https://github.com/goelhardik/ignore)

### Don't format files in obj folders [#910](https://github.com/belav/csharpier/pull/910)
CSharpier will no longer format `cs` files that are in an `obj` folder.

### CSharpier.MsBuild runs once for each framework, can it be more efficient. [#900](https://github.com/belav/csharpier/issues/900)
When CSharpier.MsBuild was in a csproj that had multiple target frameworks, it would run once for each target framework. It will now run just a single time. 

### CSharpier.MsBuild returns exit code 1 when ManagePackageVersionsCentrally is set to true [#898](https://github.com/belav/csharpier/issues/898)
CSharpier.MsBuild was not running correctly when used in a project that had centrally managed package version.

Thanks go to @adc-cjewett for reporting the bug

### Multiline comments always indented with spaces when formatting with tabs [#891](https://github.com/belav/csharpier/issues/891)
With `useTabs: true`, CSharpier was formatting multiline comments with a space instead of a tab.
```c#
// input
public class Foo
{
	/**
	 * comment
	 */
	public class Bar { }
}

// 0.24.1
public class Foo
{
 /**
  * comment
  */
	public class Bar { }
}

// 0.25.0
public class Foo
{
	/**
	 * comment
	 */
	public class Bar { }
}
```

Thanks go to @MonstraG for reporting the bug.

### File scoped namespaces should be followed by a blank line [#861](https://github.com/belav/csharpier/issues/861)
CSharpier now adds an empty line after file scoped namespaces if there is not already one
```c#
// input
namespace Namespace;
using System;

// 0.25.0
namespace Namespace;

using System;
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.24.2...0.25.0
# 0.24.2
## What's Changed
### csharpier-ignore comments force CRLF line endings [#884](https://github.com/belav/csharpier/issues/884)
In a case where 
- a file on windows (which defaults to CRLF) contained only LF
- the file contained `// csharpier-ignore` on a multi-line statement
- the file was formatted in multiple passes due to preprocessor symbols (such as an `#if DEBUG`)

CSharpier would end up formatting the file with `CRLF` on the `// csharpier-ignore` statement but `LF` in the rest of the file. The file would then fail the formatting check.

Thanks go to @pingzing for the bug report and detailed reproduction steps.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.24.1...0.24.2


# 0.24.1
## What's Changed
### 0.24.0 Regression csharpier-ignore causes blank lines between statements to be removed. [#879](https://github.com/belav/csharpier/issues/879)
```c#
// input & expected output

// csharpier-ignore
public string Example
{
  get
     {
       if (_example is not null)
         return _example;

       var number = Random.Shared.Next();

       return _example = number.ToString();
     }
}

// 0.24.0

// csharpier-ignore
public string Example
{
  get
     {
       if (_example is not null)
         return _example;
       var number = Random.Shared.Next();
       return _example = number.ToString();
     }
}
```

Thanks go to @Pentadome for reporting the regression bug.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.24.0...0.24.1


# 0.24.0
## What's Changed
### Formatting named list patterns loses code and causes compilation error [#876](https://github.com/belav/csharpier/issues/876)
```c#
// input & expected output
return list switch
{
    [var elem] => elem * elem,
    [] => 0,
    [..] elems => elems.Sum(e => e + e),
};

// 0.23.0
return list switch
{
    [var elem] => elem * elem,
    [] => 0,
    [..] => elems.Sum(e => e + e),
};

```

Thanks go to @Dragemil for reporting the bug

### CSharpier.MSBuild does not support usernames or project paths with spaces [#872](https://github.com/belav/csharpier/issues/872)
CSharpier.MSBuild would throw an exception when building a project if the username had a space, or if the project path had a space.

Thanks go to @ooo2003003v2 for reporting the bug.

### #pragma with long line introduces extra line break [#865](https://github.com/belav/csharpier/issues/865)
```c#
// input & expected output
if (
    e is
#pragma warning disable CS0618
    BadHttpRequestException
#pragma warning restore CS0618
    {
        Message: "______________________________________________________________________________________________________________"
    }
) { }

// 0.23.0
if (
    e is
#pragma warning disable CS0618
    BadHttpRequestException
#pragma warning restore CS0618

    {
        Message: "______________________________________________________________________________________________________________"
    }
) { }
```

Thanks go to @Denton-L for reporting the bug

### Better support for ignore on method attributes [#848](https://github.com/belav/csharpier/issues/848)
```c#
// input
public class AttributesAndMethods
{
    // csharpier-ignore - only the first attribute
    [Attribute          ]
    [Attribute          ]
    public void MethodThatShouldFormat()     { }

    [Attribute]
    // csharpier-ignore - only the second attribute
    [Attribute         ]
    public void MethodThatShouldFormat()     { }

    [Attribute  ]
    [Attribute  ]
    // csharpier-ignore - just the method
    public void MethodThatShouldNotFormat(           ) { }
}

// 0.23.0
public class AttributesAndMethods
{
    // csharpier-ignore - only the first attribute
    [Attribute          ]
    [Attribute          ]
    public void MethodThatShouldFormat()     { }

    [Attribute]
    // csharpier-ignore - only the second attribute
    [Attribute]
    public void MethodThatShouldFormat() { }

    [Attribute]
    [Attribute]
    // csharpier-ignore - just the method
    public void MethodThatShouldNotFormat() { }
}

// 0.24.0
public class AttributesAndMethods
{
    // csharpier-ignore - only the first attribute
    [Attribute          ]
    [Attribute]
    public void MethodThatShouldFormat() { }

    [Attribute]
    // csharpier-ignore - only the second attribute
    [Attribute]
    public void MethodThatShouldFormat() { }

    [Attribute]
    [Attribute]
    // csharpier-ignore - just the method
    public void MethodThatShouldNotFormat() { }
}
```

Thanks go to @Billuc for reporting the bug

### Ranged ignore applies some formatting when multiple statements are on a line [#846](https://github.com/belav/csharpier/issues/846)
```c#
// input & expected output
void MethodName()
{
    // csharpier-ignore-start
    var packet = new List<byte>();
    packet.Add(0x0f); packet.Add(0x00);
    packet.Add(0x00); packet.Add(0x00);
    // csharpier-ignore-end
}

// 0.23.0
void MethodName()
{
    // csharpier-ignore-start
    var packet = new List<byte>();
    packet.Add(0x0f);
packet.Add(0x00);
    packet.Add(0x00);
packet.Add(0x00);
    // csharpier-ignore-end
}
```

Thanks go to @Billuc for reporting the bug

### Support scoped variables (better handling of unrecognized syntax nodes) [#839](https://github.com/belav/csharpier/issues/839)
Scoped variables are a language proposal. CSharpier has some support for printing unrecognized syntax nodes but the validation logic didn't account for them and would throw an exception
```c#
scoped Span<byte> span;
```
Thanks go to @Dragemil for reporting the bug
### Unrecognized syntax nodes lose comments [#869](https://github.com/belav/csharpier/issues/869)
CSharpier now supports printing commends on unrecognized nodes.
```c#
// comment on unrecognized node
scoped Span<byte> span;
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.23.0...0.24.0


# 0.23.0
## Breaking Changes
### Make compile errors public when using CSharpier.Core [#799](https://github.com/belav/csharpier/issues/799)
Previously `CodeFormatter.Format(unformattedCode)` and its overloads returned only the formatted code. It now returns a result object.
```c#
public class CodeFormatterResult
{
    public string Code { get; }
    public IEnumerable<Diagnostic> CompilationErrors { get; }
}
```

This is a breaking change. There were also a number of types that should not have been `public` that were made `internal`.

Thanks go to @verdverm for the suggestion
## What's Changed
### Allow comment-description suffix on csharpier-ignore comments [#835](https://github.com/belav/csharpier/issues/835)
It is now possible to include a suffix on `csharpier-ignore` comments. The description must be seperated from the comment by at least one - character.
```c#
// csharpier-ignore - class copied as-is from another project
public class Unformatted     { 
        private string     unformatted;
}

// csharpier-ignore-start -- class copied as-is from another project
public class Unformatted1     { }
public class Unformatted2     { }
// csharpier-ignore-end
```
Thanks go to @strepto for the suggestion

### Fix formatting for open generics [#832](https://github.com/belav/csharpier/issues/832)
```c#
// 0.22.1
typeof(AnExceptionallyLongAndElaborateClassNameToMakeAnExampleRegardingOpenGenerics<
    ,
>).MakeGenericType(typeof(string), typeof(int));

// 0.23.0
typeof(AnExceptionallyLongAndElaborateClassNameToMakeAnExampleRegardingOpenGenerics<,>).MakeGenericType(
    typeof(string),
    typeof(int)
);
```


Thanks go to @jonstodle for reporting the issue

### #region should be indented based on context [#812](https://github.com/belav/csharpier/issues/812)
Previously the preceding whitespace was left as is on `#region` and `#endregion` which resulted undesired formatting.
```c#
// 0.22.1
public class ClassName
{
            #region Ugly methods
    public int LongUglyMethod()
    {    
        return 42;
    }
            #endregion
}

// 0.23.0
public class ClassName
{
    #region Ugly methods
    public int LongUglyMethod()
    {    
        return 42;
    }
    #endregion
}
```
Thanks go to @jods4 for reporting the issue
### Return statement followed by linq query syntax not indenting correctly [#811](https://github.com/belav/csharpier/issues/811)
```c#
// 0.22.1
return from i in Enumerable.Range(0, 10)
let i2 = i * i
where i2 < 100
select new { Square = i2, Root = i };

// 0.23.0
return from i in Enumerable.Range(0, 10)
    let i2 = i * i
    where i2 < 100
    select new { Square = i2, Root = i };
```

Thanks go to @jods4 for reporting the issue

### Array and dictionary initializers should break in some cases to improve readability [#809](https://github.com/belav/csharpier/issues/809)
```c#
// 0.22.1
var dictionaryInitializer = new Dictionary<int, string> { { 1, "" }, { 2, "a" }, { 3, "b" } };
int[,,] cube = { { { 111, 112 }, { 121, 122 } }, { { 211, 212 }, { 221, 222 } } };
int[][] jagged = { { 111 }, { 121, 122 } };

// 0.23.0
var dictionaryInitializer = new Dictionary<int, string>
{
    { 1, "" },
    { 2, "a" },
    { 3, "b" }
};
int[,,] cube =
{
    {
        { 111, 112 },
        { 121, 122 }
    },
    {
        { 211, 212 },
        { 221, 222 }
    }
};
int[][] jagged =
{
    { 111 },
    { 121, 122 }
};
```
### List initializer inside object initializer breaks poorly [#802](https://github.com/belav/csharpier/issues/802)
```c#
// 0.22.1
var someObject = new SomeObject { SomeArray = new SomeOtherObject[]
    {
        new SomeOtherObject { SomeProperty = 1 },
        new SomeOtherObject()
    }.CallMethod().CallMethod() };

// 0.23.0
var someObject = new SomeObject
{
    SomeArray = new SomeOtherObject[]
    {
        new SomeOtherObject { SomeProperty = 1 },
        new SomeOtherObject()
    }
        .CallMethod()
        .CallMethod()
};

```

Thanks go to @shocklateboy92 for reporting the issue
### Allow passing --config-path to cli [#777](https://github.com/belav/csharpier/issues/777)
It is now possible to pass `--config-path` to the cli for cases where it is not in the root or you want to bypass the auto location and speed up formatting requests.
```bash
dotnet csharpier . --config-path "./config/.csharpierrc"
```

Thanks go to @bdovaz for the suggestion

### Allow blank lines in query syntax [#754](https://github.com/belav/csharpier/issues/754)
It is now possible to add blank lines in query syntax expressions which can aid in readability
```c#
var result = await (
    from post in dbContext.Posts
    join blog in dbContext.Blogs on post.BlogId equals blog.Id
    
    let count = dbContext.Posts.Count(p => p.Name == post.Name)
    
    where post.Id == 1
    select new 
    {
         Post = post,
         Blog = blog,
         SamePostNameCount = count
    }
)
    .AsNoTracking()
    .FirstAsync();
```

Thanks go to @TwentyFourMinutes for the suggestion

### #if causes line after it to break when it contains an if [#666](https://github.com/belav/csharpier/issues/666)
```c#
// 0.22.1
class ClassName
{
    public void MethodName()
    {
#if !IF_STATEMENT_HERE_SHOULD_NOT_BREAK_INVOCATION_AFTER_ENDIF
        if (true)
        {
            return;
        }
#endif
        SomeObject
            .CallMethod()
            .CallOtherMethod(shouldNotBreak);
    }
}

// 0.23.0
class ClassName
{
    public void MethodName()
    {
#if !IF_STATEMENT_HERE_SHOULD_NOT_BREAK_INVOCATION_AFTER_ENDIF
        if (true)
        {
            return;
        }
#endif
        SomeObject.CallMethod().CallOtherMethod(shouldNotBreak);
    }
}

```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.22.0...0.23.0

# 0.22.1
## What's Changed
### Fix for CSharpier.MsBuild so it selects a compatible framework if the project does not target net6 or net7 [#797](https://github.com/belav/csharpier/pull/797)
This fix auto selects `net7.0` for projects that do not target `net6.0` or `net7.0`. This means the `CSharpier_FrameworkVersion` property is only required if a project is targeting < `net6.0` and `net7.0` is not installed.

Thanks go to @samtrion for submitting the fix.

# 0.22.0
## Breaking Changes
### Support only UTF8 and UTF8-BOM files [#787](https://github.com/belav/csharpier/pull/787)
Previously UTF.Unknown was used to try to determine file encodings. 
This was problematic because if a file was too small it would not properly detect the encoding.
```c#
public enum MeetingLocation
{
  Café,
  Restaurant
}
```
This file saved as UTF8 would be detected as SBCSCodePageEncoding and result in CSharpier trying to parse the following file
```c#
public enum MeetingLocation
{
  CafÄ‚Â©,
  Restaurant
}
```

CSharpier now only supports UTF8 & UTF8-BOM files. This is consistent with the IDE plugins, which stream files to CSharpier as UTF8.

Thanks go to @Meligy for reporting the problem.

### CSharpier.MSBuild support for .NET 7 [#773](https://github.com/belav/csharpier/issues/773)
CSharpier.MSBuild now multi-targets net6.0 and net7.0. As a side effect of multi-targeting, the `CSharpier_FrameworkVersion` property is now required for projects that do not target `net6.0` or `net7.0`. See https://csharpier.com/docs/MsBuild#target-frameworks

Thanks go to @OneCyrus for reporting it

## What's Changed
### Fix for CSharpier.MsBuild "Specified condition "$(CSharpier_Check)" evaluates to "" instead of a boolean" [#788](https://github.com/belav/csharpier/pull/788)
When projects referencing CSharpier.MsBuild were reloaded, they would get the error "Specified condition "$(CSharpier_Check)" evaluates to "" instead of a boolean" and fail to load.


Thanks go to @samtrion for submitting the fix.

### List Pattern support for subpattern within a slice [#779](https://github.com/belav/csharpier/issues/779)

CSharpier did not have proper support for the new c# 11 slice pattern. When a slice contained a pattern, that pattern would be lost.

```c#
// input
var someValue = someString is [var firstCharacter, .. var rest];

// 0.21.0
var someValue = someString is [var firstCharacter, ..];

// 0.22.0
var someValue = someString is [var firstCharacter, .. var rest];
```

Thanks go to @domn1995 for reporting it

### Fix for comments within expressions in interpolated strings [#774](https://github.com/belav/csharpier/issues/774)
When an interpolated string contained a comment within an expression, CSharpier was inserting a line break that resulted in invalid code.

```c#
// input
var trailingComment = $"{someValue /* Comment shouldn't cause new line */}";

// 0.21.0
var trailingComment = $"{someValue /* Comment shouldn't cause new line */
    }";

// 0.22.0
var trailingComment = $"{someValue /* Comment shouldn't cause new line */}";
```

Thanks go to @IT-CASADO for reporting it

### Always put generic type constraints onto a new line [#527](https://github.com/belav/csharpier/issues/527)
```c#
// 0.21.0
public class SimpleGeneric<T> where T : new() { }

// 0.22.0 
public class SimpleGeneric<T>
    where T : new() { }
```
### Always put constructor initializers on their own line [#526](https://github.com/belav/csharpier/issues/526)
```c#
// 0.21.0
public Initializers() : this(true) { }

public Initializers(string value) : base(value) { }

// 0.22.0
public Initializers()
    : this(true) { }

public Initializers(string value)
    : base(value) { }
```

**Full Changelog**: https://github.com/belav/csharpier/compare/0.21.0...0.22.0


# 0.21.0
## What's Changed
### Support file scoped types [#748](https://github.com/belav/csharpier/issues/748)
CSharpier now supports a file scoped type
```c#
file class FileScopedClass
{
    // implementation
}
```

### Csharpier removes empty lines in ignored blocks of code [#742](https://github.com/belav/csharpier/issues/742)
In some instances csharpier was removing empty lines in `csharpier-ignore` blocks of code
```c#
// input
public class KeepLines1
{
    // csharpier-ignore-start
    private string    first;

    private string    second;
    // csharpier-ignore-end
}

// 0.20.0
public class KeepLines1
{
    // csharpier-ignore-start
    private string    first;private string    second;
    // csharpier-ignore-end
}
```

Thanks go to @MonstraG for reporting it

### Await + LINQ query syntax indents incorrectly [#740](https://github.com/belav/csharpier/issues/740)
```c#
// 0.20.0
var result = await from thing in Things
from otherThing in OtherThings
from finalThing in SomethingAsync(thing, otherThing)
select finalThing;

// 0.21.0
var result = await
    from thing in Things
    from otherThing in OtherThings
    from finalThing in SomethingAsync(thing, otherThing)
    select finalThing;
```
Thanks go to @domn1995 for reporting it.

### Break anonymous object creation when there are more than two properties [#753](https://github.com/belav/csharpier/issues/753)
Object initializers break when they have more than two properties. For example
```c#
var x = new Thing
{
    Post = post,
    Blog = blog,
    SamePostNameCount = count
};
```

Anonymous object initializers were not included in this logic prior to 0.21.0
```c#
// 0.20.0
var result =
    from post in Posts
    select new { Post = post, Blog = blog, SamePostNameCount = count };

// 0.21.0
var result =
    from post in Posts
    select new
    {
        Post = post,
        Blog = blog,
        SamePostNameCount = count
    };
```

Thanks go to @TwentyFourMinutes for reporting it.

### Support net7 [#756](https://github.com/belav/csharpier/pull/756)
The CSharpier dotnet tool now works with net6 or net7.

### Fix for ignoring subfolders in node_modules [#762](https://github.com/belav/csharpier/pull/762)
CSharpier was not properly ignoring .cs files when they were in a subfolder of node_modules

Thanks go to @snebjorn for reporting the bug.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.20.0...0.21.0


# 0.20.0
## What's Changed
### Improve Tuple formatting [#735](https://github.com/belav/csharpier/issues/#735)
Tuples would break poorly in some cases
```c#
// 0.19.2

public async Task<(ILookup<string, int> someLookup, ILookup<int, string> reverseLookup, ILookup<
        string,
        ClassName
    > thirdLookup)> CreateLookups()
{
    return (null, null);
}

public void TuplesAsInput(
    (int myInt, string myString, ClassName myClassNameInstance, Dictionary<
        int,
        string
    > wordList) inputArgs
)
{
    // do something
}

// 0.20.0
public async Task<(
    ILookup<string, int> someLookup,
    ILookup<int, string> reverseLookup,
    ILookup<string, ClassName> thirdLookup
)> CreateLookups()
{
  return (null, null);
}

public void TuplesAsInput(
    (
        int myInt,
        string myString,
        ClassName myClassNameInstance,
        Dictionary<int, string> wordList
    ) inputArgs
 )
 {
   // do something
 }
```

Thanks go to @BenjaBobs for reporting the bug.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.19.2...0.20.0


# 0.19.2
## What's Changed
### .NET Tool Crashes When Run Concurrently [#728](https://github.com/belav/csharpier/issues/733)

Fixed another edge case with running csharpier concurrently.

Thanks go to @Kurt-von-Laven for reporting the bug.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.19.1...0.19.2

# 0.19.1
## What's Changed
### CSharpier crashes when run multiple times simultaneously [#728](https://github.com/belav/csharpier/issues/728)

The new caching for CSharpier didn't properly handle multiple CSharpier processes formatting at the same time. This is most common when using CSharpier.MsBuild in a solution with multiple projects.

Thanks go to @pingzing for reporting the bug.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.19.0...0.19.1


# 0.19.0
## What's Changed
### Adding a cache to speed up formatting. [#692](https://github.com/belav/csharpier/issues/692)
CSharpier now caches information about files that it has formatted to speed up subsequent runs.  
By default the following are used as cache keys and a file is only formatted if one of them has changed.

- CSharpier Version
- CSharpier Options
- Content of the file

The cache is stored at [LocalApplicationData]/CSharpier/.formattingCache.

### Ignore node_modules [#699](https://github.com/belav/csharpier/issues/699)

CSharpier now ignores any files within a node_modules folder.

Thanks go to @RichiCoder1 for the suggestion and @SubjectAlpha for the implementation.

### Extra space before curly brace in array initializer [#693](https://github.com/belav/csharpier/issues/693)

```c#
// 0.18.0
public class ClassName
{
    public int[] SomeArray { get; set; } =  { 1, 2, 3 };
}
// 0.19.0
public class MyClass
{
    public int[] SomeArray { get; set; } = { 1, 2, 3 };
}

```

Thanks go to @TiraelSedai for reporting the bug.

**Full Changelog**: https://github.com/belav/csharpier/compare/0.18.0...0.19.0


# 0.18.0
## What's Changed
### Initial C# 11 support [#686](https://github.com/belav/csharpier/pull/686)
CSharpier can format the following c# 11 features
- Raw string literals
- Generic attributes
- Static abstract members in interfaces
- Newlines in string interpolation expressions **CSharpier will leave existing new lines within expressions and not add new ones**
- List Patterns
- UTF8 string literals
- Unsigned right shift operator
- Checked operator
- Generic math

### use relative file path in CommandLineFormatter [#680](https://github.com/belav/csharpier/pull/680)
CSharpier now outputs relative or absolute file paths so that they are clickable in terminals.
```
dotnet csharpier .

# csharpier 0.17.0
Error Invalid.cs - Failed to compile so was not formatted.

# csharpier 0.18.0
Error ./Invalid.cs - Failed to compile so was not formatted.

dotnet csharpier c:/src

# csharpier 0.17.0
Error Invalid.cs - Failed to compile so was not formatted.

# csharpier 0.18.0
Error c:/src/Invalid.cs - Failed to compile so was not formatted.
```

Thanks go to @dlech

### Invalid code for comments inside expressions in verbatim interpolated strings [#679](https://github.com/belav/csharpier/issues/679)
```c#
// input
var someValue =
    $@"
    {
        // comment
        "hi"
    }
    ";
// 0.17.0
var someValue =
    $@"
    {
        // comment "hi"}
    ";
// 0.18.0
var someValue =
    $@"
    {
        // comment
        "hi"
    }
    ";
```
Thanks go to @ivan-razorenov
### CSharpier ranged ignore [#678](https://github.com/belav/csharpier/issues/678)
CSharpier now has the ability to ignore a range of statements or members. See [Ignore](https://csharpier.com/docs/Ignore) for more details
```c#
// csharpier-ignore-start
var unformatted =        true;
var unformatted =        true;
// csharpier-ignore-end
```
Thanks go to @pingzing

**Full Changelog**: https://github.com/belav/csharpier/compare/0.17.0...0.18.0


# 0.17.0
## What's Changed

- MSBuild Task target too late? Breakpoints are not hit [#674](https://github.com/belav/csharpier/issues/674)
- Excessive indent level with lambda as the only method call argument [#669](https://github.com/belav/csharpier/issues/669)
- Empty (or malformed) .csproj file will cause csharpier to fail. [#665](https://github.com/belav/csharpier/issues/665)
- #endif retains extra blank lines [#660](https://github.com/belav/csharpier/issues/660)
- Option for indentation  [#645](https://github.com/belav/csharpier/issues/645)
- Small bug with formatting LINQ queries with multiple orderby fields [#643](https://github.com/belav/csharpier/issues/643)
- Consistently Indent By 4 Spaces [#617](https://github.com/belav/csharpier/issues/617)
- Conditional access edge cases [#603](https://github.com/belav/csharpier/issues/603)
- Improve formatting for casting [#407](https://github.com/belav/csharpier/issues/407)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.16.0...0.17.0

# 0.16.0
## What's Changed

- fix: ignore file detection when directory contains period [#634](https://github.com/belav/csharpier/pull/634)
- Format switch statement consistently with other code. [#624](https://github.com/belav/csharpier/pull/624)
- CodeFormatter should accept SyntaxTree [#621](https://github.com/belav/csharpier/issues/621)
- Add support for netstandard 2.0 to CSharpier.Core [#619](https://github.com/belav/csharpier/pull/619)
- Indent c style multiline comments correctly when they switch indentation. [#606](https://github.com/belav/csharpier/issues/606)
- Member access should break [#600](https://github.com/belav/csharpier/issues/600)
- SuppressNullableWarningExpression ( !. ) does not break consistenly [#596](https://github.com/belav/csharpier/issues/596)
- Turn CSharpier.com into a proper website. [#505](https://github.com/belav/csharpier/issues/505)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.15.1...0.16.0

# 0.15.1
## What's Changed
- Set CSharpier.MsBuild as DevelopmentDependency. [#607](https://github.com/belav/csharpier/pull/607)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.15.0...0.15.1
 
# 0.15.0
## Breaking Changes
- `CSharpier.MsBuild` now requires .NET6 [#565](https://github.com/belav/csharpier/issues/565)

## What's Changed
- .csharpierignore causes csharpier to be significantly slower [#594](https://github.com/belav/csharpier/issues/594)
- Support for // csharpier-ignore [#581](https://github.com/belav/csharpier/issues/581)
- Multiline comments are not properly indented. [#580](https://github.com/belav/csharpier/issues/580)
- Generics + ObjectCreationExpression should break consistently [#578](https://github.com/belav/csharpier/issues/578)
- Extra blank lines should be removed at the end of a method [#575](https://github.com/belav/csharpier/issues/575)
- Null conditional operator does not break consistently [#561](https://github.com/belav/csharpier/issues/561)
- Enum members should follow the rules for new lines [#553](https://github.com/belav/csharpier/issues/553)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.14.0...0.15.0

# 0.14.0
## What's Changed
- File with no preprocessor symbols formats twice. [#555](https://github.com/belav/csharpier/issues/555)
- A namespace with `assembly` attribute and `using` causes two newlines [#551](https://github.com/belav/csharpier/issues/551)
- Wrapping arithmetic expressions not stacked/chopped down [#547](https://github.com/belav/csharpier/issues/547)
- Use UTF8 for piping in/out to CLI to support unicode characters  [#545](https://github.com/belav/csharpier/issues/545)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.13.0...0.14.0

# 0.13.0
## What's Changed
- Incorrect indentation in Method chain inside Initializer [#529](https://github.com/belav/csharpier/issues/529)
- Allow empty lines before comments in enums [#524](https://github.com/belav/csharpier/issues/524)
- For with empty statement should have space. [#523](https://github.com/belav/csharpier/issues/523)
- Empty lines are not respected with break and continue [#520](https://github.com/belav/csharpier/issues/520)
- Extra Whitespace in empty anonymous initializer [#519](https://github.com/belav/csharpier/issues/519)
- Class that ends with comment does not retain extra line before comment [#513](https://github.com/belav/csharpier/issues/513)
- Join Clause with Type losing Type [#508](https://github.com/belav/csharpier/issues/508)
- Give cli bad path, you get an exception [#506](https://github.com/belav/csharpier/issues/506)
- Double blank lines appearing in top level statements [#501](https://github.com/belav/csharpier/issues/501)
- VisualStudio Extension [#499](https://github.com/belav/csharpier/issues/499)
- Rider Plugin [#498](https://github.com/belav/csharpier/issues/498)
- CSharpier.MSBuild may have mismatched version with CLI [#490](https://github.com/belav/csharpier/issues/490)
- Break object initializers if there are 3 or more properties [#446](https://github.com/belav/csharpier/issues/446)
- Force lines before and after some members. [#285](https://github.com/belav/csharpier/issues/285)
- Formatting may conflict with StyleCopAnalayzers [#13](https://github.com/belav/csharpier/issues/13)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.12.0...0.13.0

# 0.12.0
## Breaking Changes
- If a file that fails to compile is piped to csharpier, csharpier now writes an error message on std error and return a 1 exit code.  

## What's Changed
- Nested Initializers should break [#487](https://github.com/belav/csharpier/issues/487)
- Adding --pipe-multiple-files and other changes to support vscode extension [#283](https://github.com/belav/csharpier/pull/495)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.11.1...0.12.0

# 0.11.2 (CSharpier.MSBuild only)
## What's Changed
- CSharpier.MSBuild 0.11.1 is not published correctly [#481](https://github.com/belav/csharpier/issues/481)

# 0.11.1
## What's Changed
- base should merge in an invocation chain [#473](https://github.com/belav/csharpier/issues/473)
- File with multiple newlines at the end keeps them [#464](https://github.com/belav/csharpier/issues/464)
- Extra space in generic with omitted types [#463](https://github.com/belav/csharpier/issues/463)
- Object creation still uses SpaceBrace [#462](https://github.com/belav/csharpier/issues/462)
- Empty Initializer gets double whitespace [#461](https://github.com/belav/csharpier/issues/461)
- Support C# 10 and .Net 6 [#448](https://github.com/belav/csharpier/issues/448)
- Always break nested Conditionals  [#434](https://github.com/belav/csharpier/issues/434)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.10.0...0.11.1

# 0.10.0
## What's Changed
- try-finally without catch clause is formatted strangely. [#454](https://github.com/belav/csharpier/issues/454)
- Nested FixedStatements should break [#438](https://github.com/belav/csharpier/issues/438)
- Disabled text validation fails with trailing whitespace [#428](https://github.com/belav/csharpier/issues/428)
- Vertically Align Curly Braces [#423](https://github.com/belav/csharpier/issues/423)
- Crash On Empty Config File [#421](https://github.com/belav/csharpier/issues/421)
- Conditional in Arguments should indent. [#419](https://github.com/belav/csharpier/issues/419)
- Chained assignments formatting can be improved [#417](https://github.com/belav/csharpier/issues/417)
- Improve ConditionalExpression in ReturnStatement formatting [#416](https://github.com/belav/csharpier/issues/416)
- Pattern Matching edge cases [#413](https://github.com/belav/csharpier/issues/413)
- Implement proper logging. [#406](https://github.com/belav/csharpier/issues/406)
- (finally) Improve formatting of InvocationExpressions [#7](https://github.com/belav/csharpier/issues/7)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.9...0.10.0

# 0.9.9
## Breaking Changes
- Require the directoryOrFile argument when not piping into to stdin [#381](https://github.com/belav/csharpier/issues/381)

## What's Changed
- SwitchExpression + Pattern edge cause causes extra line and poor formatting [#408](https://github.com/belav/csharpier/issues/408)
- NewLines not retained before lock statement [#401](https://github.com/belav/csharpier/issues/401)
- Better error handling when given a csproj or sln file [#398](https://github.com/belav/csharpier/issues/398)
- CSharpierignore not taken into account when supplying . as the directory [#392](https://github.com/belav/csharpier/issues/392)
- SwitchStatement with When breaks even with body of switch [#387](https://github.com/belav/csharpier/issues/387)
- Respect new lines between case statements [#383](https://github.com/belav/csharpier/issues/383)
- Line breaks in "when" clause in SwitchExpression [#382](https://github.com/belav/csharpier/issues/382)
- Block loses extra lines [#378](https://github.com/belav/csharpier/issues/378)
- RecordDeclaration should format consistently with ConstructorDeclaration [#371](https://github.com/belav/csharpier/issues/371)
- Conditional breaking without indentation [#345](https://github.com/belav/csharpier/issues/345)
- Improve formatting of pattern matching (IsPatternExpression, BinaryPattern, etc) [#154](https://github.com/belav/csharpier/issues/154)
- Code in IfDirective can't currently be formatted [#15](https://github.com/belav/csharpier/issues/15)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.8...0.9.9

# 0.9.8
## What's Changed
- Remove all configuration options except for print width. [#358](https://github.com/belav/csharpier/issues/358)
- Array Rank not breaking [#353](https://github.com/belav/csharpier/issues/353)
- SwitchStatement should SpaceBrace [#352](https://github.com/belav/csharpier/issues/352)
- ObjectInitializer keeping brace on same line [#336](https://github.com/belav/csharpier/issues/336)
- ObjectInitializer in CollectionInitializer breaking [#335](https://github.com/belav/csharpier/issues/335)
- Better format do-while [#317](https://github.com/belav/csharpier/issues/317)
- Blocks inside of other blocks are getting an extra new line. [#316](https://github.com/belav/csharpier/issues/316)
- Implicit Object Creation breaking  [#302](https://github.com/belav/csharpier/issues/302)
- ForEachVariableStatement not breaking/indenting consistently with regular ForEachStatement [#300](https://github.com/belav/csharpier/issues/300)
- MethodDeclaration with Constraints not breaking before brace [#299](https://github.com/belav/csharpier/issues/299)
- Constructor with Base edge cases [#298](https://github.com/belav/csharpier/issues/298)
- Nested Generics in Variable Declaration [#295](https://github.com/belav/csharpier/issues/295)
- #pragma or trailing comment causes breaking in Object Initializer [#252](https://github.com/belav/csharpier/issues/252)
- Verbatim string with mismatched line endings triggers "failed syntax tree validation" [#244](https://github.com/belav/csharpier/issues/244)
- SwitchExpression formatting. [#237](https://github.com/belav/csharpier/issues/237)
- Empty Method should keep braces on same line [#133](https://github.com/belav/csharpier/issues/133)
- Improving formatting for edge cases of ForStatement [#112](https://github.com/belav/csharpier/issues/112)
- ConditionalExpression indentation [#83](https://github.com/belav/csharpier/issues/83)
- BinaryExpression Grouping [#37](https://github.com/belav/csharpier/issues/37)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.7...0.9.8

# 0.9.7
## What's Changed
- New overload for `Doc.GroupWithId()` [#334](https://github.com/belav/csharpier/issues/334)
- Improve formatting by grouping parenthesized expressions and indenting them if they break. [#328](https://github.com/belav/csharpier/issues/328)
- Improve formatting of IsPattern in IfStatement [#327](https://github.com/belav/csharpier/issues/327)
- Improve formatting of the condition in a do-while [#326](https://github.com/belav/csharpier/issues/326)
- Always break statements without braces. [#303](https://github.com/belav/csharpier/issues/303)
- Empty Line being added with Array Type [#301](https://github.com/belav/csharpier/issues/301)
- Implicit Array Initializer does not format braces consistently with other statements. [#297](https://github.com/belav/csharpier/issues/297)
- Format checked like a invocation expression with an argument list [#270](https://github.com/belav/csharpier/issues/270)
- Attribute should newline before close paren [#257](https://github.com/belav/csharpier/issues/257)
- Tuple with VariableDeclaration [#251](https://github.com/belav/csharpier/issues/251)
- Record - does not format consistently with a class. [#233](https://github.com/belav/csharpier/issues/233)
- CSharpier.Playground should only publish with new released version [#224](https://github.com/belav/csharpier/issues/224)
- Attributes on parameters [#204](https://github.com/belav/csharpier/issues/204)
- Improve Lambda Formatting - indent expression body and break in a way to minimize new lines. [#176](https://github.com/belav/csharpier/issues/176)
- Format ObjectCreationExpression with Initializer consistently [#113](https://github.com/belav/csharpier/issues/113)
- Improve formatting of long Catch Clauses [#86](https://github.com/belav/csharpier/issues/86)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.6...0.9.7

# 0.9.6
## What's Changed
- Add options to write the formatted file to stdout and accept a file from stdin [#282](https://github.com/belav/csharpier/issues/282)
- Implement ConditionalGroup doc type [#278](https://github.com/belav/csharpier/issues/278)
- Optimize some hot paths to speed up formatting. [#277](https://github.com/belav/csharpier/issues/277)
- Implement Align Doc Type [#276](https://github.com/belav/csharpier/issues/276)
- Improve formatting of ClassDeclaration with BaseList + Constraints [#275](https://github.com/belav/csharpier/issues/275)
- Switch tests to width 100 so they line up with default option [#256](https://github.com/belav/csharpier/issues/256)
- Improving formatting of generics + variable declarations. [#240](https://github.com/belav/csharpier/pull/240)
- Improve Forrmatting of Field with lambda and generics [#236](https://github.com/belav/csharpier/issues/236)
- Improve Formatting of object initialiser syntax [#234](https://github.com/belav/csharpier/issues/234)
- Improve formatting of generic methods and constructors [#94](https://github.com/belav/csharpier/issues/94)
- Improve formatting of field with generics [#47](https://github.com/belav/csharpier/issues/47)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.5...0.9.6

# 0.9.5
## What's Changed
- CSharpier.MSBuild does not work with dotnet watch run [#228](https://github.com/belav/csharpier/issues/228)
- Leading comments interfering with breaking InitializerExpression [#217](https://github.com/belav/csharpier/issues/217)
- \#endregion is getting indented more on each format [#216](https://github.com/belav/csharpier/issues/216)
- Some files getting extra new lines on each format [#215](https://github.com/belav/csharpier/issues/215)
- File that fails check should give some indication of the formatting that was missing. [#182](https://github.com/belav/csharpier/issues/182)
- Missing nodes in SyntaxNodeComparer need better reporting. [#160](https://github.com/belav/csharpier/issues/160)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.4...0.9.5

# 0.9.4
## What's Changed
- Interpolated verbatim string is not handling line endings [#221](https://github.com/belav/csharpier/issues/221)
- CLI Support for multiple targets [#220](https://github.com/belav/csharpier/issues/220)
- Add support for nuget package that inject msbuild step to run csharpier [#218](https://github.com/belav/csharpier/issues/218)
- Loops without braces [#202](https://github.com/belav/csharpier/issues/202)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.3...0.9.4

# 0.9.3
## What's Changed
- RecordDeclaration with Generics produces invalid code [#201](https://github.com/belav/csharpier/issues/201)
- Formatting of auto implemented properties with access modifiers [#188](https://github.com/belav/csharpier/issues/188)
- Verbatim string literals take into account EndOfLine configuration [#183](https://github.com/belav/csharpier/issues/183)
- CSharpierIgnore & CSharpierRC from parent directories should be respected. [#181](https://github.com/belav/csharpier/issues/181)
- Break apart readme [#172](https://github.com/belav/csharpier/issues/172)
- PatternMatching includes extra spaces [#167](https://github.com/belav/csharpier/issues/167)
- Re-add async file reads [#127](https://github.com/belav/csharpier/issues/127)
- Dictionary Initializer inserts extra new line [#103](https://github.com/belav/csharpier/issues/103)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.2...0.9.3

#0.9.2
## What's Changed
- Support "auto" for endOfLine [#147](https://github.com/belav/csharpier/issues/147)
- Long Parameter Attribute should break after ending brace [#174](https://github.com/belav/csharpier/issues/174)
- Attribute on parameter should have space [#104](https://github.com/belav/csharpier/issues/104)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.1...0.9.2

# 0.9.1
## What's Changed
- Add support for .csharpierignore [#159](https://github.com/belav/csharpier/issues/159)
- Break before BinaryOperator [#152](https://github.com/belav/csharpier/issues/152)
- LeadingComments affect breaking [#149](https://github.com/belav/csharpier/issues/149)
- Ignore generated files by default [#140](https://github.com/belav/csharpier/issues/140)
- Return with BinaryExpression [#137](https://github.com/belav/csharpier/issues/137)
- IsPattern breaking inside of IfStatement [#130](https://github.com/belav/csharpier/issues/130)
- SpaceBrace causing breaking when it shouldn't [#100](https://github.com/belav/csharpier/issues/100)
- Implement Formatting Options with Configuration File [#10](https://github.com/belav/csharpier/issues/10)

**Full Changelog**: https://github.com/belav/csharpier/compare/0.9.0...0.9.1










































