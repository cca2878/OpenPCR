using global::OpenPCR.Runtime.Api;
namespace OpenPCR.Runtime.Api
{
	[global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1, Size = 64)]
	public struct Matrix4x4 : global::System.IEquatable<global::OpenPCR.Runtime.Api.Matrix4x4>, global::System.IFormattable
	{
		public float m00;
		public float m10;
		public float m20;
		public float m30;
		public float m01;
		public float m11;
		public float m21;
		public float m31;
		public float m02;
		public float m12;
		public float m22;
		public float m32;
		public float m03;
		public float m13;
		public float m23;
		public float m33;
		[global::OpenPCR.Migration("d111e696-02e6-4f9c-879b-1544d5e714b8")]
		public bool Equals(global::OpenPCR.Runtime.Api.Matrix4x4 other)
		{
			return m00 == other.m00 && m10 == other.m10 && m20 == other.m20 && m30 == other.m30 &&
				m01 == other.m01 && m11 == other.m11 && m21 == other.m21 && m31 == other.m31 &&
				m02 == other.m02 && m12 == other.m12 && m22 == other.m22 && m32 == other.m32 &&
				m03 == other.m03 && m13 == other.m13 && m23 == other.m23 && m33 == other.m33;
		}
		[global::OpenPCR.Migration("39b2b96d-e3db-4fb0-b9f4-d532b3be1ea6")]
		public string ToString(string format, global::System.IFormatProvider formatProvider)
		{
			if (string.IsNullOrEmpty(format)) format = "F5";
			formatProvider ??= global::System.Globalization.NumberFormatInfo.InvariantInfo;
			return string.Format(global::System.Globalization.NumberFormatInfo.InvariantInfo, "{0}\t{1}\t{2}\t{3}\n{4}\t{5}\t{6}\t{7}\n{8}\t{9}\t{10}\t{11}\n{12}\t{13}\t{14}\t{15}\n",
				m00.ToString(format, formatProvider), m01.ToString(format, formatProvider), m02.ToString(format, formatProvider), m03.ToString(format, formatProvider),
				m10.ToString(format, formatProvider), m11.ToString(format, formatProvider), m12.ToString(format, formatProvider), m13.ToString(format, formatProvider),
				m20.ToString(format, formatProvider), m21.ToString(format, formatProvider), m22.ToString(format, formatProvider), m23.ToString(format, formatProvider),
				m30.ToString(format, formatProvider), m31.ToString(format, formatProvider), m32.ToString(format, formatProvider), m33.ToString(format, formatProvider));
		}
	}
}
