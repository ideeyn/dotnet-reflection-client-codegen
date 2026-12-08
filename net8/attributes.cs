// Custom metadata attributes that drive Dart/PHP/TS generation and semver lifecycle

namespace codegen.shared.functions;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = false)]
public class NeedTokenAttribute : Attribute { } // marks endpoints that require session header in generated clients

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Class, Inherited = false)]
public class DontGenerate_fromJsonAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Class, Inherited = false)]
public class Generate_toJsonAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Class, Inherited = false)]
public class Generate_copyWithAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Class, Inherited = false)]
public class Generate_fromFirebaseAttribute : Attribute { }

[AttributeUsage(AttributeTargets.All, AllowMultiple = false)]
public sealed class DeprecatedAttribute(string since) : Attribute
{
    public string Since { get; } = since; // emitted as @Deprecated(...) in generated Dart/TS
}

[AttributeUsage(AttributeTargets.All, AllowMultiple = false)]
public sealed class NewAttribute(string since) : Attribute
{
    public string Since { get; } = since; // safe to change freely without deprecation, as long the version mentioned her is not live yet
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class DevToolsAttribute : Attribute { } // to mark dev-tool endpoints

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class Generator_flutterAttribute : Attribute { }

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public class Generator_laravelAttribute : Attribute { }
