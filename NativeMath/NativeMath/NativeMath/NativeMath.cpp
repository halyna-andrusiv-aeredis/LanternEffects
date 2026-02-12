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