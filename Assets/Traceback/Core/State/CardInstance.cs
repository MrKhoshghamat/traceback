namespace Traceback.Core
{
    public sealed class CardInstance
    {
        public CardInstance(int instanceId, string templateId)
        {
            InstanceId = instanceId;
            TemplateId = templateId;
        }

        public int InstanceId { get; }

        public string TemplateId { get; }
    }
}
