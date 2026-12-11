# Inspecting compiled DM with DMDisassembler

DMDisassembler reads the `.json` produced by OpenDream's DMCompiler, not a
BYOND `.dmb`. Use the compiler and disassembler from the same checkout so their
bytecode formats match.

After following [Building](../README.md#building), save this example as `example.dm` in the
repository root:

```dm
/obj/example/proc/SayHello()
    return "Hello"
```

From that directory, compile the example and open its disassembly prompt:

```sh
dotnet bin/DMCompiler/DMCompiler.dll example.dm
dotnet bin/DMDisassembler/DMDisassembler.dll example.json
```

At the prompt, enter the commands below. `select` takes the full type path;
`decompile` takes a procedure name on that type, without parentheses.

```text
search type /obj/example
select /obj/example
list procs
decompile SayHello
exit
```

Use `help` to see the other commands. For example, `dump-types` writes
`__od_types_example.txt` next to the compiled JSON.

To dump all procedures without entering the prompt, run:

```sh
dotnet bin/DMDisassembler/DMDisassembler.dll example.json dump-all
```

This writes `example.dmd` alongside `example.json`, replacing any existing
dump. For an automated check instead of a dump, pass `crash-on-test` in place
of `dump-all`. That mode exits with status 1 if any procedure fails to
disassemble, or 0 on success.
