using System.Collections.Generic;
using Game.Combat;
using Game.Data;
using Game.Quest;
using NUnit.Framework;

namespace Game.Tests
{
    public class StoryFlowTests
    {
        private static Story MakeStory(params string[] actionTypes)
        {
            var story = new Story { Name = "测试剧情" };
            foreach (string type in actionTypes)
            {
                story.Actions.Add(new StoryAction { type = type, value = type });
            }
            return story;
        }

        [Test]
        public void StartResetsCursorResultAndJumpState()
        {
            var flow = new StoryFlow();
            flow.Start(MakeStory("DIALOG", "SET_MAP"));
            flow.RequestJumpDialogs();
            flow.Result = "3";
            StoryAction action;
            Assert.That(flow.TryAdvance(out action), Is.True);

            flow.Start(MakeStory("LOG"));
            Assert.That(flow.Result, Is.EqualTo("0"));
            Assert.That(flow.JumpDialogs, Is.False);
            Assert.That(flow.TryAdvance(out action), Is.True);
            Assert.That(action.type, Is.EqualTo("LOG"));
        }

        [Test]
        public void TryAdvanceWalksActionsAndEndsStory()
        {
            var flow = new StoryFlow();
            flow.Start(MakeStory("DIALOG", "SET_MAP", "LOG"));
            StoryAction action;
            Assert.That(flow.TryAdvance(out action), Is.True);
            Assert.That(action.type, Is.EqualTo("DIALOG"));
            Assert.That(flow.TryAdvance(out action), Is.True);
            Assert.That(action.type, Is.EqualTo("SET_MAP"));
            Assert.That(flow.TryAdvance(out action), Is.True);
            Assert.That(action.type, Is.EqualTo("LOG"));
            Assert.That(flow.TryAdvance(out action), Is.False);
            Assert.That(action, Is.Null);
        }

        [Test]
        public void JumpDialogsOnlySkipsConsecutiveDialogActions()
        {
            var flow = new StoryFlow();
            flow.Start(MakeStory("DIALOG", "DIALOG", "SET_MAP", "DIALOG"));
            flow.RequestJumpDialogs();

            Assert.That(flow.BeginAction("DIALOG"), Is.True);
            Assert.That(flow.BeginAction("DIALOG"), Is.True);
            Assert.That(flow.BeginAction("SET_MAP"), Is.False);
            Assert.That(flow.JumpDialogs, Is.False);
            Assert.That(flow.BeginAction("DIALOG"), Is.False);
        }

        [Test]
        public void FindMatchingResultMatchesRetAndConditionsInOrder()
        {
            var previous = DataHooks.JudgeConditionHandler;
            try
            {
                DataHooks.JudgeConditionHandler = condition => condition.type == "ok";
                var story = new Story { Name = "分支剧情" };
                story.Results.Add(new StoryResult { ret = "1", type = "story", value = "不应命中" });
                story.Results.Add(new StoryResult
                {
                    ret = "2",
                    type = "story",
                    value = "条件不成立",
                    Conditions = new List<Condition> { new Condition { type = "no" } }
                });
                story.Results.Add(new StoryResult
                {
                    ret = "2",
                    type = "story",
                    value = "命中",
                    Conditions = new List<Condition> { new Condition { type = "ok" } }
                });
                story.Results.Add(new StoryResult { ret = "2", type = "story", value = "后续分支" });
                var flow = new StoryFlow();
                flow.Start(story);
                flow.Result = "2";

                StoryResult match = flow.FindMatchingResult();
                Assert.That(match, Is.Not.Null);
                Assert.That(match.value, Is.EqualTo("命中"));

                flow.Result = "不存在的分支";
                Assert.That(flow.FindMatchingResult(), Is.Null);
            }
            finally
            {
                DataHooks.JudgeConditionHandler = previous;
            }
        }

        [Test]
        public void FindMatchingResultDefaultsNullRetToZero()
        {
            var story = new Story { Name = "默认结果" };
            story.Results.Add(new StoryResult { type = "story", value = "默认分支" });
            var flow = new StoryFlow();
            flow.Start(story);
            StoryResult match = flow.FindMatchingResult();
            Assert.That(match, Is.Not.Null);
            Assert.That(match.ret, Is.EqualTo("0"));
        }
    }
}
