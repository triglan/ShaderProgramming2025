#version 330

layout(location=0) out vec4 FragColor;

uniform sampler2D u_TexID;
uniform float u_Time;        // 시간, 떨어지는 물방울 애니메이션용

in vec2 v_Tex;

vec4 DropWater()
{
    vec2 uv = v_Tex;
    float t = u_Time;

    // 물방울 위치 초기값과 속도
    vec2 drops[3];
    drops[0] = vec2(0.3, 0.1 + 0.3 * t); // 속도 조절
    drops[1] = vec2(0.6, 0.4 + 0.2 * t);
    drops[2] = vec2(0.8, 0.7 + 0.25 * t);

    float intensity = 0.0;

    for(int i = 0; i < 3; i++)
    {
        // 화면 아래로 떨어지면 위로 재배치
        float y = drops[i].y;
        if(y > 1.0) y -= 1.0;

        vec2 dropPos = vec2(drops[i].x, y);

        // 거리 계산
        float dist = length(uv - dropPos);

        // 물방울 크기, 아래로 갈수록 살짝 늘어나게
        float radius = 0.03 + 0.02 * (uv.y - dropPos.y); 
        radius = max(radius, 0.03);

        // 가우시안 밝기
        intensity += exp(-dist * 50.0);
    }

    vec4 color = texture(u_TexID, uv);
    color.rgb += intensity * 0.5; // 물방울 밝기 합성

    return color;
}

vec4 Lens()
{
	// 화면 중심 좌표 (0~1 범위)
    vec2 center = vec2(0.5, 0.5);

    // 현재 픽셀 상대 좌표 (중심 기준)
    vec2 dir = v_Tex - center;

    // 거리 계산
    float radius = length(dir);

    // 볼록 렌즈 왜곡 강도
    float strength = 0.5; // 강할수록 중앙 확대 효과 강함

    // 볼록 렌즈 왜곡: r' = r + k * r^2
    float factor = 1.0 + strength * (radius * radius);

    // 왜곡 적용
    vec2 uv = center + dir * factor;

    // 텍스처 좌표 클램핑
    uv = clamp(uv, 0.0, 1.0);

    // 텍스처 샘플링
    return texture(u_TexID, uv);
}


void main()
{
	//FragColor = texture(u_TexID, vec2(v_Tex.x, 1-v_Tex.y));
	//FragColor = vec4(v_Tex, 0, 1);
	//FragColor = Lens();
    FragColor = DropWater();

}
