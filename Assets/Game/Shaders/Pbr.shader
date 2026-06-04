Shader "TwsShader/BasePbr"
{
	Properties
	{
		_MainTex("Texture", 2D) = "white" {}
		_BumpMap ("Normal Map", 2D) = "bump" {}
		_Tint("Tint", Color) = (1 ,1 ,1 ,1)
		[Gamma] _Metallic("Metallic", Range(0, 1)) = 0 //金属度要经过伽马校正
		_Smoothness("Smoothness", Range(0, 1)) = 0.5

		_MetallicMap ("Metallic Map", 2D) = "white" {}
		_LightScale("LightScale", Range(0, 10)) = 1

		_EmissionMap ("Emission Map", 2D) = "black" {}
		_Emission("_Emission", Color) = (0 ,0 ,0 ,0)

	}

	SubShader
	{
		Tags {
		"RenderType" = "Opaque"
		"RenderPipeline" = "UniversalPipeline"
		}

		Pass
		{
			Tags {
				"LightMode" = "UniversalForward"
			}

			HLSLPROGRAM
			#pragma target 3.0
			#pragma vertex vert
			#pragma fragment frag

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			#define HALF_MIN_SQRT 0.0078125
			#define HALF_MIN 6.103515625e-5
			#define PI 3.1415926

			// CBUFFER_START(UnityPerMaterial)
				float4 _Tint;
				float4 _Emission;
				float _Metallic;
				float _Smoothness;
				float4 _MainTex_ST;
				float4 _BumpMap_ST;
				float4 _MetallicMap_ST;
				float4 _EmissionMap_ST;
				float _LightScale ;
				
			// CBUFFER_END

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);

			TEXTURE2D(_MetallicMap);
			SAMPLER(sampler_MetallicMap);


			TEXTURE2D(_BumpMap);
			SAMPLER(sampler_BumpMap);

			TEXTURE2D(_EmissionMap);
			SAMPLER(sampler_EmissionMap);

			#pragma multi_compile_instancing
			struct a2v
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float2 uv : TEXCOORD0;
				float4 tangent : TANGENT; 
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct v2f
			{
				float4 positionCS : SV_POSITION;
				float4 uv : TEXCOORD0;
				float3 normalWS : TEXCOORD1;
				float3 positionWS : TEXCOORD2;
				float4 TtoW0 : TEXCOORD3;  
                float4 TtoW1 : TEXCOORD4;  
                float4 TtoW2 : TEXCOORD5; 
				float4 uv2 : TEXCOORD6; 
				UNITY_VERTEX_OUTPUT_STEREO
				
			};


			v2f vert(a2v v)
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID(v);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
				o.positionCS = TransformObjectToHClip(v.positionOS);
				o.positionWS = TransformObjectToWorld(v.positionOS);
				o.uv.xy = TRANSFORM_TEX(v.uv, _MainTex);
				o.uv.zw = TRANSFORM_TEX(v.uv, _MetallicMap);
				o.uv2.xy = TRANSFORM_TEX(v.uv, _BumpMap);
				o.uv2.zw = TRANSFORM_TEX(v.uv, _EmissionMap);
				o.normalWS = TransformObjectToWorldNormal(v.normalOS);
				o.normalWS = normalize(o.normalWS);


				// float3 worldPos = TransformObjectToWorld( v.vertex).xyz;  
                // fixed3 worldNormal = o.normalWS
                float3 worldTangent = TransformObjectToWorldDir(v.tangent.xyz);  
                float3 worldBinormal = cross(o.normalWS, worldTangent) * v.tangent.w; 

				o.TtoW0 = float4(worldTangent.x, worldBinormal.x, o.normalWS.x, o.positionWS.x);  
                o.TtoW1 = float4(worldTangent.y, worldBinormal.y, o.normalWS.y, o.positionWS.y);  
                o.TtoW2 = float4(worldTangent.z, worldBinormal.z, o.normalWS.z, o.positionWS.z);  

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
                        Light addlight = GetAdditionalLight(idx, i.positionWS);//定义在lightling库里的方法 返回一个灯光类型的数据
                        if(addlight.distanceAttenuation>0)
                        {
                            light = addlight;
                            break;
                        }
                     }
                }
                return light;
            }
			half4 frag(v2f i) : SV_Target
			{
				Light mainLight = getLight(i);
				float3 bump = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv2.xy));
				float3 normalWS  = normalize(half3(dot(i.TtoW0.xyz, bump), dot(i.TtoW1.xyz, bump), dot(i.TtoW2.xyz, bump)));
				float3 lightDirWS = mainLight.direction;
				float3 viewDirWS = normalize(_WorldSpaceCameraPos.xyz-i.positionWS.xyz);
				float3 halfVector = normalize(lightDirWS+viewDirWS);

				float nDotL = max(0, dot(normalWS, lightDirWS));
				float nDotV = max(0, dot(normalWS, viewDirWS));
				float vDotH = max(0, dot(halfVector, viewDirWS));
				float lDotH = max(0, dot(halfVector, lightDirWS));
				float lDotH2 = max(0.1f, pow(lDotH,2));
				float nDotH = max(0, dot(normalWS, halfVector));

				float3 albedo = _Tint * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy);
				float3 metallic = _Metallic * SAMPLE_TEXTURE2D(_MetallicMap, sampler_MetallicMap, i.uv.zw);
				float3 emission = _Emission * SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv2.zw);

				float Kd = kDieletricSpec.a - metallic * kDieletricSpec.a;

				float perceptualRoughness = 1 - _Smoothness;
				float roughness = max(perceptualRoughness * perceptualRoughness, HALF_MIN_SQRT);
				float roughness2 = max(roughness*roughness, HALF_MIN);

				float divisorD = pow(nDotH*nDotH*(roughness2-1)+1.00001f,2);
				float D = roughness2/divisorD;
				float V = 1/(lDotH2*(roughness+0.5));
				float Fspec = D*V;
				float Ks = lerp(kDieletricSpec.rgb, albedo, metallic);

				float3 diffColor =  Kd * albedo * mainLight.color * nDotL * _LightScale ;
				float3 specColor = Ks * albedo * Fspec * mainLight.color * nDotL * _LightScale ;
				float3 DirectLightResult = diffColor + specColor;

				half3 ambient_GI = SampleSH(normalWS);
				float3 iblDiffuseResult = ambient_GI * Kd * albedo;

				float mip_roughness = perceptualRoughness * (1.7 - 0.7 * perceptualRoughness);
				float3 refDirWS = reflect(-viewDirWS, normalWS);

				half mip = mip_roughness * UNITY_SPECCUBE_LOD_STEPS;
				half4 encodedIrradiance = SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0, samplerunity_SpecCube0, refDirWS, mip);

				float3 iblSpecular = albedo * DecodeHDREnvironment(encodedIrradiance, unity_SpecCube0_HDR);

				float surfaceReduction = 1.0 / (roughness2 + 1.0);
				float grazingTerm = saturate(_Smoothness + 1 - Kd);
				float fresnelTerm = pow(1.0 - nDotV, 4);
				half3 iblBrdf = surfaceReduction * lerp(Ks, grazingTerm, fresnelTerm);

				float3 iblSpecularResult = iblSpecular * iblBrdf;
				float3 IndirectResult = iblDiffuseResult + iblSpecularResult + emission;

				float4 result = float4(DirectLightResult + IndirectResult, 1);

				return result;
			}
			ENDHLSL
		}
	}
} 