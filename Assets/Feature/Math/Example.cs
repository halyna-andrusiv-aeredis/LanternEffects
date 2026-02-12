using System;
using System.Runtime.InteropServices;
using UnityEngine;

[StructLayout(LayoutKind.Sequential)]
public struct Vec2
{
	public float x;
	public float y;
};

public class Example : MonoBehaviour
{
	void Start()
	{
		Vec2 v;
		v = new Vec2 { x = 3, y = 4 };
		Debug.Log(NativeMath.Length(v));
		
		NativeMath.Normalize(ref v);
		Debug.Log($"Normalized {v.x} {v.y}");

		IntPtr p;
		p = NativeMath.CreateVec2(10, 20);
		v = Marshal.PtrToStructure<Vec2>(p);
		Debug.Log($"From native {v.x} {v.y}");
		
		NativeMath.DestroyVec2(p);
		
		p = NativeMath.CreateBytes();
		byte[] managedArray = new byte[2];
		Marshal.Copy(p, managedArray, 0, 2);
		Debug.Log($"From native buffer {managedArray[0]} {managedArray[1]}");
		
		NativeMath.FreeBytes(p);

		byte[] bytes = new byte[2];
		NativeMath.FillBytes(bytes, 2);
		Debug.Log($"From managed buffer {bytes[0]} {bytes[1]}");
		
		
	}
}