using HeavyHaulers.Vehicle;
using NUnit.Framework;
using UnityEngine;

namespace HeavyHaulers.Tests
{
    public sealed class CompanyCareerRuntimeServicesTests
    {
        [Test]
        public void CareerServicesPublishOneSaveAndBoardToStreamedObjects()
        {
            GameObject saveObject = new GameObject("CareerSave");
            GameObject boardObject = new GameObject("ContractBoard");
            CompanySaveSystem save = saveObject.AddComponent<CompanySaveSystem>();
            CompanyContractBoard board = boardObject.AddComponent<CompanyContractBoard>();
            int notifications = 0;
            System.Action handler = () => notifications++;

            CompanyCareerRuntimeServices.ServicesChanged += handler;
            try
            {
                CompanyCareerRuntimeServices.Configure(save, board);

                Assert.That(CompanyCareerRuntimeServices.CareerSave, Is.SameAs(save));
                Assert.That(CompanyCareerRuntimeServices.ContractBoard, Is.SameAs(board));
                Assert.That(notifications, Is.EqualTo(1));

                CompanyCareerRuntimeServices.Configure(save, board);
                Assert.That(notifications, Is.EqualTo(1), "Unchanged service references should not trigger duplicate initialization.");

                CompanyCareerRuntimeServices.Configure(null, null);
                Assert.That(CompanyCareerRuntimeServices.CareerSave, Is.Null);
                Assert.That(CompanyCareerRuntimeServices.ContractBoard, Is.Null);
                Assert.That(notifications, Is.EqualTo(2), "Clearing a career must notify streamed services to drop stale references.");
            }
            finally
            {
                CompanyCareerRuntimeServices.ServicesChanged -= handler;
                CompanyCareerRuntimeServices.Configure(null, null);
                Object.DestroyImmediate(saveObject);
                Object.DestroyImmediate(boardObject);
            }
        }
    }
}
