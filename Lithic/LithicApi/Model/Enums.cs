using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LithicApi.Model
{
    public enum EnvironmentType
    {
        Sandbox,
        Production
    }

    public enum AccountState
    {
        Active,
        Paused
    }

    public enum KybWorkflowType
    {
        KYB_BASIC,
        KYB_BYO
    }

    public enum KycWorkflowType
    {
        KYC_ADVANCED,
        KYC_BASIC,
        KYC_BYO
    }

    public enum DocumentType
    {
        COMMERCIAL_LICENSE,
        DRIVERS_LICENSE,
        PASSPORT,
        PASSPORT_CARD,
        VISA
    }

    public enum CardType
    {
        MERCHANT_LOCKED,
        PHYSICAL,
        SINGLE_USE,
        VIRTUAL,
        UNLOCKED
    }

    public enum SpendLimitDuration
    {
        TRANSACTION, MONTHLY, ANNUALLY, FOREVER
    }

    public enum CardState
    {
        CLOSED, OPEN, PAUSED, PENDING_ACTIVATION, PENDING_FULFILLMENT
    }

    public enum FundingSourceState
    {

    }

    public enum FundingSourceType
    {
        CARD_DEBIT,
        DEPOSITORY_CHECKING,
        DEPOSITORY_SAVINGS
    }

    public enum TransactionResult
    {
        APPROVED,
        DECLINED
    }
}