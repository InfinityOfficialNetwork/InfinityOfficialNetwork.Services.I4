using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfinityOfficialNetwork.Services.IFS.StorageSubsystem.Database;
public partial class StorageDbContext : DbContext
{
	public StorageDbContext(DbContextOptions options) : base(options)
	{ }

	public DbSet<VersionRecord> VersionRecords => Set<VersionRecord>();
	public DbSet<FileRecord> FileRecords => Set<FileRecord>();
	public DbSet<FileDirectoryMapRecord> FileDirectoryMapRecords => Set<FileDirectoryMapRecord>();
	public DbSet<StreamRecord> StreamRecords => Set<StreamRecord>();
	public DbSet<SegmentRecord> SegmentRecords => Set<SegmentRecord>();
	public DbSet<FileStreamMapRecord> FileStreamMapRecords => Set<FileStreamMapRecord>();
	public DbSet<StreamSegmentMapRecord> StreamSegmentMapRecords => Set<StreamSegmentMapRecord>();
	public DbSet<BlobRecord> BlobRecords => Set<BlobRecord>();
	public DbSet<MetadataRecord> MetadataRecords => Set<MetadataRecord>();
	public DbSet<FileMetadataMapRecord> FileMetadataMapRecords => Set<FileMetadataMapRecord>();
}

public record DatasetRecord
{
	public required long Id { get; set; }
	public string? Name { get; set; }
	
	public long RootDirectoryId { get; set; }
}


public record VersionRecord
{
	public required long Id { get; set; }
	public required DateTimeOffset Timestamp { get; set; }
}

public record FileRecord
{
	public required long Id { get; set; }

	public required long FirstVersionId { get; set; }
	public long LastVersionId { get; set; } = long.MaxValue;

	public required bool IsDirectory { get; set; }
}

public record FileDirectoryMapRecord
{
	public required long FileId { get; set; }

	//null parent is for root
	public long? ParentId { get; set; }

	public required long FirstVersionId { get; set; }
	public long LastVersionId { get; set; } = long.MaxValue;

	public required byte[] FileName { get; set; }
}

public record StreamRecord
{
	public required long Id { get; set; }

	public required long FirstVersionId { get; set; }
	public long LastVersionId { get; set; } = long.MaxValue;

	//ads streams will be in form 'ADS:$NAME' to avoid conflict
	public required byte[] StreamName { get; set; }

	public required long StreamLength { get; set; }
}

public record FileStreamMapRecord
{
	public required long FileId { get; set; }   // FK to File
	public required long StreamId { get; set; } // FK to Stream

	public required long FirstVersionId { get; set; }
	public long LastVersionId { get; set; } = long.MaxValue;
}

public record SegmentRecord
{
	public required long Id { get; set; }
	public required long PageNumber { get; set; }

	public required long FirstVersionId { get; set; }
	public long LastVersionId { get; set; } = long.MaxValue;

	public required long BlobId { get; set; }

	public required bool IsDiff { get; set; }//means is diff from the next version (ie, this = diff(next,this.diff_data))
}

public record StreamSegmentMapRecord
{
	public required long StreamId { get; set; } // FK to Stream
	public required long SegmentId { get; set; }
	public required long SegmentPageNumber { get; set; }   // CFK to Blob

	public required long FirstVersionId { get; set; }
	public long LastVersionId { get; set; } = long.MaxValue;
}

public record BlobRecord
{
	public required long Id { get; set; }
	public required byte[] Data { get; set; }

	public required byte[] Sha1Hash { get; set; }
}


public record MetadataRecord
{
	public required long Id { get; set; }
	public required DateTimeOffset CreationTime { get; set; }
	public required DateTimeOffset LastAccessTime { get; set; }
	public required DateTimeOffset LastWriteTime { get; set; }
	public required DateTimeOffset ChangeTime { get; set; }
	public required uint FileAttributes { get; set; }
}

public record FileMetadataMapRecord
{
	public required long FileId { get; set; }
	public required long MetadataId { get; set; }
	public required long FirstVersionId { get; set; }
	public long LastVersionId { get; set; } = long.MaxValue;
}