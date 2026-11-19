USE [MssShippingArchive]
GO

/****** Object:  Table [dbo].[OperationState]    Script Date: 11/10/2026 ******/
SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

-- One record per operation, written by Mss.Services.OperationStateService.
-- Holds the same information displayed by the XOperationView, plus the
-- time the record was last updated.
CREATE TABLE [dbo].[OperationState](
  [OperationName] varchar(100) NOT NULL,
  [FriendlyName] varchar(255) NOT NULL,
  [Status] varchar(20) NOT NULL,
  [State] varchar(500) NOT NULL,
  [ExtendedState] varchar(max) NOT NULL,
  [Details] varchar(max) NOT NULL,
  [UpdatedOn] datetime NOT NULL,
 CONSTRAINT [PK_OperationState] PRIMARY KEY CLUSTERED
(
  [OperationName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
