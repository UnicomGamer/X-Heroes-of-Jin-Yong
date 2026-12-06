--[[
金庸群侠传X 技能逻辑扩展

]]--

local Tools = CS.Game.Core.Tools
local Debug = CS.UnityEngine.Debug
local LuaTool = CS.Game.Core.LuaTool
local CommonSettings = CS.Game.Core.CommonSettings
local RuntimeData = CS.Game.Core.RuntimeData
local Color = CS.UnityEngine.Color

--技能覆盖范围
function SKILL_getSize(skill ,sprite, size)
	return size
end

--技能施展范围
function SKILL_getCastSize(skill ,sprite, size)
	return size
end

