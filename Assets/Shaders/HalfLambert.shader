
Shader "TwsShader/HalfLambert"
{
    Properties
    {
        _Tint("_Tint", Color) = (1,1,1,1)
        _MainTex("_MainTex (albedo)", 2D) = "white" {}
		_Specular ("Specular", Color) = (1, 1, 1, 1)
		_Gloss ("Gloss", Range(8.0, 256)) = 80
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        LOD 100

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
		
			HLSLPROGRAM
			
		
			
			#pragma vertex vert
			#pragma fragment frag
            // #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"



			
		

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float3 normal:NORMAL;
                // UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
            };

          //  CBUFFER_START(UnityPerMaterial)
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _Specular;
            float4 _MainTex_ST;
			float _Gloss;
            half4 _Tint;
           // CBUFFER_END
            v2f vert (appdata v)
            {
                // UNITY_SETUP_INSTANCE_ID(v)
                v2f o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.worldNormal = TransformObjectToWorldNormal(v.normal);
                o.worldPos = TransformObjectToWorld(v.vertex.xyz);
                return o;
            }

            Light getLight(v2f i)
            {
                Light light = GetMainLight();
                if( light.distanceAttenuation == 0)
                {
                     int addLightsCount = GetAdditionalLightsCount();//定义在lighting库函数的方法 返回一个额外灯光的数量
                     for (int idx = 0; idx < addLightsCount; idx++)
                     {
                        Light addlight = GetAdditionalLight(idx, i.worldPos);//定义在lightling库里的方法 返回一个灯光类型的数据
                        if(addlight.distanceAttenuation>0)
                        {
                            light = addlight;
                            break;
                        }
                     }
                }
                return light;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 col = SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex, i.uv);
                half3 worldNormal = normalize(i.worldNormal);  
                Light light = getLight(i);
                half3 worldLightDir = normalize(light.direction);
                half3 diffuse = light.distanceAttenuation * light.color.rgb *col.rgb * saturate(dot(worldNormal,worldLightDir)* 0.5 + 0.5);
                half3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
				half3 halfDir = normalize(worldLightDir + viewDir);
				half3 specular = light.distanceAttenuation * light.color.rgb * _Specular.rgb * pow(max(0, dot(worldNormal, halfDir)), _Gloss);
                return half4((diffuse + specular)*_Tint.rgb  ,col.a);

            }
            ENDHLSL
       
        }
    }
    FallBack "Specular"
}
