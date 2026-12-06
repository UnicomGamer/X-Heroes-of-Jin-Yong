--[[
金庸群侠传X 逻辑语法扩展脚本

]]--

local Tools = luanet.import_type('Game.Core.Tools')
local Debug = luanet.import_type('UnityEngine.Debug')
local LuaTool = luanet.import_type('Game.Core.LuaTool')
local CommonSettings = luanet.import_type('Game.Core.CommonSettings')
local RuntimeData = luanet.import_type('Game.Core.RuntimeData')

--需要扩展的判断条件写在这里
TriggerLogic_pluginConditions = {
	"is_zhujue_name", --判断主角名字是否等于
}

--逻辑实现写在这里
function TriggerLogic_judge(condition)
	
	if(condition.type=="is_zhujue_name") then
		return RuntimeData.Instance.Team[0].Name == condition.value
	end
	
end

--不要改本函数
function TriggerLogic_getExtensionConditions()
	return LuaTool.MakeStringArray(TriggerLogic_pluginConditions)
end