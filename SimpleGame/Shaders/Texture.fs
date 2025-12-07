#version 330

layout(location=0) out vec4 FragColor;

uniform sampler2D u_TexID;
uniform sampler2D u_TexID1;
uniform int u_Method;   //0:normal, 1:BlurH, 2:BlurV, 3:Merge
uniform float u_Time;        // 시간, 떨어지는 물방울 애니메이션용

const float weight[5] = float[] (0.227027, 0.1945946, 0.1216216, 0.054054, 0.016216);
uniform float u_Exposure;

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

vec4 RetroFilter(vec2 uv)
{
    vec4 color = texture(u_TexID, uv);

    // 1. 채도 낮추기 (그레이톤 느낌)
    float gray = dot(color.rgb, vec3(0.3, 0.59, 0.11)); // luminance 계산
    color.rgb = mix(color.rgb, vec3(gray), 0.5); // 0.5 비율로 섞기

    // 2. 살짝 색조 조정 (레트로 느낌의 따뜻한 톤)
    color.r *= 1.1; // 빨강 강조
    color.g *= 1.05; // 초록 살짝 강조
    color.b *= 0.9; // 파랑 감소

    // 3. 대비 조정
    color.rgb = (color.rgb - 0.5) * 1.2 + 0.5;

    // 4. 톤 클램핑
    color.rgb = clamp(color.rgb, 0.0, 1.0);

    return color;
}

vec4 Pixelization(){
    float Pixel = (sin(u_Time) + 1) * 50;
    float tx = floor(v_Tex.x * Pixel) / Pixel; // v_Tex.x = 0~1 -> 0, 0.2, 0.4 ...
    float ty = floor(v_Tex.y* Pixel) / Pixel; // 0~1 -> 0, 0.2, 0.4 ...
    return texture(u_TexID, vec2(tx, ty));
}

vec4 BlurH()
{             
    vec2 tex_offset = 1.0 / textureSize(u_TexID, 0); // gets size of single texel
    vec3 result = texture(u_TexID, v_Tex).rgb * weight[0]; // current fragment's contribution

    for(int i = 1; i < 5; ++i)
    {
        result += texture(u_TexID, v_Tex + vec2(tex_offset.x * i, 0.0)).rgb * weight[i];
        result += texture(u_TexID, v_Tex - vec2(tex_offset.x * i, 0.0)).rgb * weight[i];
    }

    return vec4(result, 1.0);
}

vec4 BlurV()
{             
    vec2 tex_offset = 1.0 / textureSize(u_TexID, 0); // gets size of single texel
    vec3 result = texture(u_TexID, v_Tex).rgb * weight[0]; // current fragment's contribution

    for(int i = 1; i < 5; ++i)
    {
        result += texture(u_TexID, v_Tex + vec2(0, tex_offset.y * i)).rgb * weight[i];
        result += texture(u_TexID, v_Tex - vec2(0, tex_offset.y * i)).rgb * weight[i];
    }

    return vec4(result, 1.0);
}

vec4 Merge()
{    
    const float gamma = 2.2;
    vec3 hdrColor = texture(u_TexID, vec2(v_Tex.x, 1-v_Tex.y)).rgb;      
    vec3 bloomColor = texture(u_TexID1, v_Tex).rgb;
    hdrColor += bloomColor; 

    // tone mapping
    vec3 result = vec3(1.0) - exp(-hdrColor * 2);

    // also gamma correct while we're at it       
    result = pow(result, vec3(1.0 / gamma));
    return vec4(result, 1.0);
} 


void main()
{
    FragColor = vec4(0);
    if(u_Method == 0)
        FragColor = texture(u_TexID, vec2(v_Tex.x, 1-v_Tex.y));
    else if(u_Method == 1)
        FragColor = BlurH();
    else if(u_Method == 2)
        FragColor = BlurV();
    else if(u_Method == 3)
        FragColor = Merge();
    else
        FragColor = texture(u_TexID, vec2(v_Tex.x, 1-v_Tex.y));
        
	//FragColor = texture(u_TexID, vec2(v_Tex.x, 1-v_Tex.y));
	//FragColor = vec4(v_Tex, 0, 1);
	//FragColor = Lens();
    //FragColor = DropWater();
    //FragColor = RetroFilter(v_Tex);
    //FragColor = Pixelization();


}
