using System;
using System.Runtime.InteropServices;

static class NativeMath
{
	const string DLL_NAME = "NativeMath";
	
	[DllImport(DLL_NAME)]
	public static extern float Length(Vec2 v);
	
	[DllImport(DLL_NAME)]
	public static extern void Normalize(ref Vec2 v);
	
	[DllImport(DLL_NAME)]
	public static extern IntPtr CreateVec2(float x, float y);
	
	[DllImport(DLL_NAME)]
	public static extern void DestroyVec2(IntPtr v);
	
	[DllImport(DLL_NAME)]
	public static extern IntPtr CreateBytes();

	[DllImport(DLL_NAME)]
	public static extern void FreeBytes(IntPtr buffer);
	
	[DllImport(DLL_NAME)]
	public static extern void FillBytes(byte[] buffer, int size);
	

	[DllImport(DLL_NAME)]
	public static extern void SpawnBatch(
		IntPtr particles, 
		int totalCount, 
		[In] float[] posX, 
		[In] float[] posY, 
		[In] float[] posZ, 
		int lanternCount, 
		int amountPerLantern,
		int startIndex
	);
}