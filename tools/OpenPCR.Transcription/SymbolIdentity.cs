using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;

namespace OpenPCR.Transcription
{
	public sealed class AuditProblem
	{
		public string Code, Member, Message;
		public Location Location;
		public AuditProblem(string code, string member, string message, Location location) { Code = code; Member = member; Message = message; Location = location; }
	}
	public static class SymbolIdentity
	{
		public static Compilation WithMetadataProjectReferences(Compilation compilation, CancellationToken cancellationToken = default)
		{
			// IDE workspaces use source project references; build/CLI use emitted metadata.
			// Emit the current dependency in memory so compiler-generated contracts are identical.
			foreach (var reference in compilation.References.OfType<CompilationReference>().ToArray())
			{
				var dependency = WithMetadataProjectReferences(reference.Compilation, cancellationToken);
				using (var image = new MemoryStream())
				{
					var result = dependency.Emit(image, cancellationToken: cancellationToken);
					if (!result.Success) throw new InvalidOperationException("Cannot emit project reference " + dependency.AssemblyName + ": " + string.Join("; ", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
					compilation = compilation.ReplaceReference(reference, MetadataReference.CreateFromImage(image.ToArray(), reference.Properties));
				}
			}
			return compilation;
		}
		public static string TypeKey(ITypeSymbol t) => TypeKey(t, null);

		private static string TypeKey(ITypeSymbol t, INamedTypeSymbol? owner)
		{
			if (t is INamedTypeSymbol n)
			{
				// Roslyn puts inherited type arguments on ContainingType. CLR signatures flatten
				// them outermost first, even on a nested type with no type parameters of its own.
				if (n.IsGenericType && (!n.IsDefinition || owner != null && !SymbolEqualityComparer.Default.Equals(owner, n)))
				{
					var chain = new Stack<INamedTypeSymbol>();
					for (var x = n; x != null; x = x.ContainingType) chain.Push(x);
					var arguments = chain.SelectMany(x => x.TypeArguments).Select(arg => TypeKey(arg, owner));
					return TypeKey(n.OriginalDefinition) + "<" + string.Join(",", arguments) + ">";
				}
				var names = new Stack<string>(); for (var x = n; x != null; x = x.ContainingType) names.Push(x.MetadataName);
				return (n.ContainingNamespace.IsGlobalNamespace ? "" : n.ContainingNamespace.ToDisplayString() + ".") + string.Join("+", names);
			}
			if (t is IArrayTypeSymbol a) return TypeKey(a.ElementType, owner) + "[" + new string(',', a.Rank - 1) + "]";
			if (t is IPointerTypeSymbol p) return TypeKey(p.PointedAtType, owner) + "*";
			if (t is ITypeParameterSymbol g)
			{
				if (g.TypeParameterKind == TypeParameterKind.Method) return "!!" + g.Ordinal;
				int position = g.Ordinal;
				for (var x = g.ContainingType?.ContainingType; x != null; x = x.ContainingType) position += x.Arity;
				return "!" + position;
			}
			return t.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat).Replace("global::", "");
		}
		public static string Signature(ISymbol s)
		{
			string Type(ITypeSymbol type) => TypeKey(type, s.ContainingType);
			string Parameter(IParameterSymbol parameter) => (parameter.RefKind == RefKind.None ? "" : parameter.RefKind.ToString().ToLowerInvariant() + " ")
				+ Type(parameter.Type) + (parameter.IsParams ? " params" : "");
			if (s is IMethodSymbol m)
			{
				var tp = m.TypeParameters; var ps = m.Parameters; var rt = m.ReturnType;
				return (m.MethodKind == MethodKind.Constructor ? ".ctor" : m.MetadataName + (tp.Length == 0 ? "" : "`" + tp.Length)) + "(" + string.Join(",", ps.Select(Parameter)) + ")" + (m.MethodKind == MethodKind.Constructor ? "" : ":" + Type(rt));
			}
			if (s is IPropertySymbol p) return "property " + p.MetadataName + "(" + string.Join(",", p.Parameters.Select(Parameter)) + "):" + Type(p.Type);
			if (s is IFieldSymbol f) return "field " + f.Name + ":" + Type(f.Type);
			if (s is IEventSymbol e) return "event " + e.Name + ":" + Type(e.Type);
			return s.Kind.ToString().ToLowerInvariant() + " " + s.Name;
		}
		public static string Key(ISymbol s) => TypeKey(s.ContainingType) + "::" + Signature(s);
	}
}
