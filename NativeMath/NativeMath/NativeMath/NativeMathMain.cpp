// NativeMath.cpp : Defines the functions for the static library.
//

#include "pch.h"
#include "framework.h"
#include <cmath>
struct Vec2
{
	float x;
	float y;
};

extern "C" __declspec(dllexport)
float Length(Vec2 v)
{
	return sqrtf(v.x * v.x + v.y * v.y);
}

extern "C" __declspec(dllexport)
void Normalize(Vec2* v)
{
	float len = sqrtf(v->x * v->x + v->y * v->y);
	v->x /= len;
	v->y /= len;
}

extern "C" __declspec(dllexport)
Vec2* CreateVec2(float x, float y)
{
	Vec2* v = new Vec2();
	v->x = x;
	v->y = y;
	return v;
}

extern "C" __declspec(dllexport)
void DestroyVec2(Vec2* v)
{
	delete v;
}

extern "C" __declspec(dllexport)
char* CreateBytes()
{
	char* buffer = (char*)malloc(2);
	buffer[0] = 3;
	buffer[1] = 5;
	return buffer;
}

extern "C" __declspec(dllexport)
void FreeBytes(char* buffer)
{
	free(buffer);
}

extern "C" __declspec(dllexport)
void FillBytes(char* buffer, int size)
{
	if (size < 2)
		return;

	buffer[0] = 3;
	buffer[1] = 5;
}

struct Particle
{
	float x, y,z;
	float vx, vy, vz;
	float life;
	float speedMult;
};


extern "C" __declspec(dllexport)
void SpawnBatch(Particle* particles, int totalCount, float* posX, float* posY, float* posZ, int lanternCount, int amountPerLantern, int startIndex)
{
	if (totalCount <= 0 || particles == nullptr || lanternCount <= 0) return;

	int currentIdx = startIndex;

	for (int l = 0; l < lanternCount; l++)
	{
		for (int i = 0; i < amountPerLantern; i++)
		{
			particles[currentIdx].x = posX[l];
			particles[currentIdx].y = posY[l];
			particles[currentIdx].z = posZ[l];

			particles[currentIdx].vx = ((rand() % 200) - 100) * 0.01f;
			particles[currentIdx].vy = ((rand() % 200) - 100) * 0.01f;
			particles[currentIdx].vz = ((rand() % 200) - 100) * 0.01f;

			particles[currentIdx].life = 2.0f + (rand() % 200) * 0.01f;
			particles[currentIdx].speedMult = 1.0f;

			currentIdx = (currentIdx + 1) % totalCount;
		}
	}
}


